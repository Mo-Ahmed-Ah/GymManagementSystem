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

    /* ---------- carousel: autoplay, drag, arrows and dots ---------- */
    function initCarousel(root) {
        var viewport = root.querySelector('[data-carousel-viewport]');
        var slides = Array.prototype.slice.call(root.querySelectorAll('[data-carousel-slide]'));
        var dotsBox = root.querySelector('[data-carousel-dots]');
        var prev = root.querySelector('[data-carousel-prev]');
        var next = root.querySelector('[data-carousel-next]');
        if (!viewport || slides.length === 0) return;

        var interval = parseInt(root.getAttribute('data-interval'), 10) || 5000;
        var timer = null;
        var index = 0;
        var paused = false;

        if (dotsBox) {
            dotsBox.innerHTML = '';
            slides.forEach(function (slide, i) {
                var dot = document.createElement('button');
                dot.type = 'button';
                dot.className = 'gms-carousel__dot';
                dot.setAttribute('aria-label', String(i + 1));
                dot.addEventListener('click', function () {
                    goTo(i, true);
                });
                dotsBox.appendChild(dot);
            });
        }

        function dots() {
            return dotsBox ? Array.prototype.slice.call(dotsBox.children) : [];
        }

        function isRtl() {
            return getComputedStyle(viewport).direction === 'rtl';
        }

        function isRtl() {
            return getComputedStyle(viewport).direction === 'rtl';
        }

        function nearestIndex() {
            var box = viewport.getBoundingClientRect();
            var best = 0;
            var bestDistance = Infinity;
            slides.forEach(function (slide, i) {
                var rect = slide.getBoundingClientRect();
                var distance = isRtl() ? Math.abs(rect.right - box.right) : Math.abs(rect.left - box.left);
                if (distance < bestDistance) {
                    bestDistance = distance;
                    best = i;
                }
            });
            return best;
        }

        function paintDots() {
            var all = dots();
            all.forEach(function (dot, i) {
                dot.classList.toggle('active', i === index);
                dot.setAttribute('aria-current', i === index ? 'true' : 'false');
            });
        }

        // Scroll only the card row. scrollIntoView used to drag the whole page
        // with it, which is what made the page jump while scrolling.
        function goTo(i, fromUser) {
            index = (i + slides.length) % slides.length;
            var box = viewport.getBoundingClientRect();
            var rect = slides[index].getBoundingClientRect();
            var delta = isRtl() ? (rect.right - box.right) : (rect.left - box.left);
            viewport.scrollTo({ left: viewport.scrollLeft + delta, behavior: 'smooth' });
            paintDots();
            if (fromUser) restart();
        }

        function step(delta, fromUser) {
            goTo(index + delta, fromUser);
        }

        function start() {
            stop();
            timer = window.setInterval(function () {
                if (paused || document.hidden || !inView) return;
                step(1, false);
            }, interval);
        }

        function stop() {
            if (timer) window.clearInterval(timer);
            timer = null;
        }

        function restart() {
            start();
        }

        var inView = true;
        if (window.IntersectionObserver) {
            new IntersectionObserver(function (entries) {
                entries.forEach(function (entry) { inView = entry.isIntersecting; });
            }, { threshold: 0.15 }).observe(root);
        }

        if (prev) prev.addEventListener('click', function () { step(-1, true); });
        if (next) next.addEventListener('click', function () { step(1, true); });

        viewport.addEventListener('scroll', function () {
            var found = nearestIndex();
            if (found !== index) {
                index = found;
                paintDots();
            }
        }, { passive: true });

        root.addEventListener('mouseenter', function () { paused = true; });
        root.addEventListener('mouseleave', function () { paused = false; });
        root.addEventListener('focusin', function () { paused = true; });
        root.addEventListener('focusout', function () { paused = false; });

        // Mouse drag. Touch already scrolls natively through scroll-snap.
        var dragging = false;
        var startX = 0;
        var startScroll = 0;
        viewport.addEventListener('pointerdown', function (event) {
            if (event.pointerType !== 'mouse') return;
            dragging = true;
            paused = true;
            startX = event.clientX;
            startScroll = viewport.scrollLeft;
            viewport.classList.add('is-dragging');
        });
        window.addEventListener('pointermove', function (event) {
            if (!dragging) return;
            var delta = event.clientX - startX;
            viewport.scrollLeft = startScroll + (isRtl() ? delta : -delta);
        });
        window.addEventListener('pointerup', function () {
            if (!dragging) return;
            dragging = false;
            paused = false;
            viewport.classList.remove('is-dragging');
            index = nearestIndex();
            paintDots();
            restart();
        });

        // Keyboard support when the track has focus.
        viewport.addEventListener('keydown', function (event) {
            if (event.key === 'ArrowRight') { step(isRtl() ? -1 : 1, true); }
            if (event.key === 'ArrowLeft') { step(isRtl() ? 1 : -1, true); }
        });

        index = nearestIndex();
        paintDots();
        start();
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
        Array.prototype.forEach.call(document.querySelectorAll('[data-carousel]'), initCarousel);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
