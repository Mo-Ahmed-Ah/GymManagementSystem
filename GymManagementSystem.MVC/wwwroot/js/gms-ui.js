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

        function goTo(i, fromUser) {
            index = (i + slides.length) % slides.length;
            slides[index].scrollIntoView({ behavior: 'smooth', block: 'nearest', inline: 'start' });
            paintDots();
            if (fromUser) restart();
        }

        function step(delta, fromUser) {
            goTo(index + delta, fromUser);
        }

        function start() {
            stop();
            timer = window.setInterval(function () {
                if (paused || document.hidden) return;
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

    function init() {
        initHeader();
        Array.prototype.forEach.call(document.querySelectorAll('[data-carousel]'), initCarousel);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
