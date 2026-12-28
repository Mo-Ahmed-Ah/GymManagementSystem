// Small UI helpers shared by every page: the sticky header state and the
// landing-page carousel. No framework, no build step.
(function () {
    'use strict';

    /* ---------- sticky header: a stronger state once the page scrolls ---------- */
    function initHeader() {
        var header = document.getElementById('gmsHeader');
        if (!header) return;

        var ticking = false;
        function paint() {
            var y = window.pageYOffset || document.documentElement.scrollTop || 0;
            header.classList.toggle('is-scrolled', y > 8);
            ticking = false;
        }
        function onScroll() {
            if (ticking) return;
            ticking = true;
            window.requestAnimationFrame(paint);
        }
        window.addEventListener('scroll', onScroll, { passive: true });
        paint();
    }

    /* ---------- workouts strip: a drawn scroll bar plus mouse dragging ---------- */
    function initScrollRow(root) {
        var track = root.querySelector('[data-scroll-track]');
        var bar = root.querySelector('[data-scroll-bar]');
        var thumb = root.querySelector('[data-scroll-thumb]');
        if (!track || !bar || !thumb) return;

        var dragging = false;
        var barDragging = false;
        var moved = false;
        var startX = 0;
        var startScroll = 0;

        function isRtl() {
            return getComputedStyle(track).direction === 'rtl';
        }

        function maxScroll() {
            return track.scrollWidth - track.clientWidth;
        }

        // The thumb shows how much of the row is on screen and where we are in it.
        function paint() {
            var max = maxScroll();
            if (max <= 1) {
                bar.hidden = true;
                return;
            }
            bar.hidden = false;
            var width = Math.max(track.clientWidth / track.scrollWidth * 100, 12);
            var progress = Math.min(Math.max(Math.abs(track.scrollLeft) / max, 0), 1);
            thumb.style.width = width + '%';
            thumb.style.insetInlineStart = (progress * (100 - width)) + '%';
        }

        // Where the pointer is along the bar, from the edge the row starts at.
        function progressAt(clientX) {
            var rect = bar.getBoundingClientRect();
            var x = isRtl() ? rect.right - clientX : clientX - rect.left;
            return Math.min(Math.max(x / rect.width, 0), 1);
        }

        function scrollToProgress(progress) {
            var max = maxScroll();
            if (max <= 1) return;
            track.scrollLeft = (isRtl() ? -1 : 1) * progress * max;
        }

        bar.addEventListener('pointerdown', function (event) {
            if (event.button !== 0) return;
            event.preventDefault();
            barDragging = true;
            bar.classList.add('is-dragging');
            track.classList.add('is-dragging');
            bar.setPointerCapture(event.pointerId);
            scrollToProgress(progressAt(event.clientX));
            paint();
        });

        bar.addEventListener('pointermove', function (event) {
            if (!barDragging) return;
            scrollToProgress(progressAt(event.clientX));
            paint();
        });

        function endBarDrag() {
            if (!barDragging) return;
            barDragging = false;
            bar.classList.remove('is-dragging');
            track.classList.remove('is-dragging');
        }

        bar.addEventListener('pointerup', endBarDrag);
        bar.addEventListener('pointercancel', endBarDrag);

        // Dragging the row itself with the mouse; touch scrolls natively.
        track.addEventListener('pointerdown', function (event) {
            if (event.pointerType !== 'mouse' || event.button !== 0 || maxScroll() <= 1) return;
            // stop the browser from starting a text selection while the row is dragged
            event.preventDefault();
            dragging = true;
            moved = false;
            startX = event.clientX;
            startScroll = track.scrollLeft;
            track.classList.add('is-dragging');
        });

        window.addEventListener('pointermove', function (event) {
            if (!dragging || barDragging) return;
            var delta = event.clientX - startX;
            if (Math.abs(delta) > 3) moved = true;
            // In RTL the row starts at the right edge, so the same gesture goes the other way.
            track.scrollLeft = startScroll + (isRtl() ? delta : -delta);
            paint();
        });

        function endDrag() {
            if (!dragging) return;
            dragging = false;
            track.classList.remove('is-dragging');
            paint();
        }

        window.addEventListener('pointerup', endDrag);
        window.addEventListener('pointercancel', endDrag);
        window.addEventListener('blur', endDrag);

        // A drag must not open the card link it started on.
        track.addEventListener('click', function (event) {
            if (!moved) return;
            moved = false;
            event.preventDefault();
            event.stopPropagation();
        }, true);

        // Without this Chrome drags the artwork itself instead of the row.
        track.addEventListener('dragstart', function (event) {
            event.preventDefault();
        });

        track.addEventListener('scroll', paint, { passive: true });
        window.addEventListener('resize', paint);
        if (window.ResizeObserver) {
            new ResizeObserver(paint).observe(track);
        }
        paint();
    }

    /* ---------- confirmation modal: replaces window.confirm ---------- */
    var modalResolve = null;

    function buildModal(options) {
        var backdrop = document.createElement('div');
        backdrop.className = 'gms-modal-backdrop';

        var dialog = document.createElement('div');
        dialog.className = 'gms-modal' + (options.danger ? ' gms-modal--danger' : '');
        dialog.setAttribute('role', 'dialog');
        dialog.setAttribute('aria-modal', 'true');

        var icon = document.createElement('div');
        icon.className = 'gms-modal__icon';
        var iconInner = document.createElement('i');
        iconInner.className = options.danger ? 'bi bi-exclamation-triangle-fill' : 'bi bi-question-circle-fill';
        icon.appendChild(iconInner);

        var title = document.createElement('h3');
        title.className = 'gms-modal__title';
        title.textContent = options.title || '';

        var body = document.createElement('p');
        body.className = 'gms-modal__body';
        body.textContent = options.body || '';

        dialog.appendChild(icon);
        dialog.appendChild(title);

        if (options.details) {
            var details = document.createElement('div');
            details.className = 'gms-modal__details';
            String(options.details).split('|').forEach(function (line) {
                var row = document.createElement('div');
                row.className = 'gms-modal__detail';
                row.textContent = line;
                details.appendChild(row);
            });
            dialog.appendChild(details);
        }

        dialog.appendChild(body);

        var actions = document.createElement('div');
        actions.className = 'gms-modal__actions';

        var cancel = document.createElement('button');
        cancel.type = 'button';
        cancel.className = 'btn gms-modal__cancel';
        cancel.textContent = options.cancelLabel || 'Cancel';

        var ok = document.createElement('button');
        ok.type = 'button';
        ok.className = 'btn gms-modal__ok' + (options.danger ? ' gms-modal__ok--danger' : '');
        ok.textContent = options.okLabel || 'Confirm';

        actions.appendChild(cancel);
        actions.appendChild(ok);
        dialog.appendChild(actions);
        backdrop.appendChild(dialog);

        return { backdrop: backdrop, cancel: cancel, ok: ok };
    }

    function askConfirm(options) {
        return new Promise(function (resolve) {
            var parts = buildModal(options);
            var done = false;

            function finish(result) {
                if (done) return;
                done = true;
                document.removeEventListener('keydown', onKey);
                parts.backdrop.classList.remove('is-open');
                window.setTimeout(function () {
                    if (parts.backdrop.parentNode) parts.backdrop.parentNode.removeChild(parts.backdrop);
                }, 160);
                resolve(result);
            }

            function onKey(event) {
                if (event.key === 'Escape') finish(false);
                if (event.key === 'Enter') finish(true);
            }

            parts.cancel.addEventListener('click', function () { finish(false); });
            parts.ok.addEventListener('click', function () { finish(true); });
            parts.backdrop.addEventListener('click', function (event) {
                if (event.target === parts.backdrop) finish(false);
            });
            document.addEventListener('keydown', onKey);

            document.body.appendChild(parts.backdrop);
            window.requestAnimationFrame(function () { parts.backdrop.classList.add('is-open'); });
            parts.ok.focus();
        });
    }

    window.gmsConfirm = askConfirm;

    function optionsFrom(element) {
        return {
            title: element.getAttribute('data-confirm-title') || '',
            body: element.getAttribute('data-confirm-body') || '',
            details: element.getAttribute('data-confirm-details') || '',
            okLabel: element.getAttribute('data-confirm-ok') || '',
            cancelLabel: element.getAttribute('data-confirm-cancel') || '',
            danger: element.getAttribute('data-confirm-danger') !== 'false'
        };
    }

    function initConfirm() {
        document.addEventListener('submit', function (event) {
            var form = event.target;
            if (!form || !form.hasAttribute || !form.hasAttribute('data-confirm-title')) return;
            if (form.getAttribute('data-confirmed') === '1') return;
            event.preventDefault();
            askConfirm(optionsFrom(form)).then(function (ok) {
                if (!ok) return;
                form.setAttribute('data-confirmed', '1');
                form.submit();
            });
        }, true);

        document.addEventListener('click', function (event) {
            var link = event.target.closest ? event.target.closest('a[data-confirm-title]') : null;
            if (!link) return;
            event.preventDefault();
            askConfirm(optionsFrom(link)).then(function (ok) {
                if (ok && link.href) window.location.href = link.href;
            });
        });
    }

    function init() {
        initHeader();
        initConfirm();
        Array.prototype.forEach.call(document.querySelectorAll('[data-scroll-row]'), initScrollRow);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
