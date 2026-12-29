// The workouts carousel: one centred card, the neighbours lower and faded,
// arrows, and an autoplay that yields to the person using it.
(function () {
    'use strict';

    function each(list, fn) { for (var i = 0; i < list.length; i++) { fn(list[i], i); } }

    function initCarousel(root) {
        var track = root.querySelector('[data-carousel-track]');
        var slides = root.querySelectorAll('[data-slide]');
        var prev = root.querySelector('[data-carousel-prev]');
        var next = root.querySelector('[data-carousel-next]');
        if (!track || slides.length === 0) { return; }

        var index = 0;
        var timer = null;
        var paused = false;
        var DELAY = 5500;

        function rtl() {
            return getComputedStyle(document.documentElement).direction === 'rtl';
        }

        function metrics() {
            var slide = slides[0];
            var style = getComputedStyle(slide);
            var width = slide.getBoundingClientRect().width;
            var gap = parseFloat(getComputedStyle(track).columnGap || getComputedStyle(track).gap || '0') || 0;
            var viewport = root.querySelector('[data-carousel-viewport]');
            var vw = viewport ? viewport.getBoundingClientRect().width : root.getBoundingClientRect().width;
            return { width: width, gap: gap, viewport: vw };
        }

        function paint(animate) {
            var m = metrics();
            var center = (m.viewport - m.width) / 2;
            var offset = center - index * (m.width + m.gap);
            var sign = rtl() ? -1 : 1;
            track.style.transition = animate ? 'transform .6s cubic-bezier(.2,.7,.2,1)' : 'none';
            track.style.transform = 'translate3d(' + (sign * offset).toFixed(2) + 'px,0,0)';

            each(slides, function (slide, i) {
                slide.classList.toggle('is-active', i === index);
                slide.classList.toggle('is-near', Math.abs(i - index) === 1);
                slide.setAttribute('aria-hidden', i === index ? 'false' : 'true');
            });
        }

        function go(step, manual) {
            var count = slides.length;
            index = (index + step + count) % count;
            paint(true);
            if (manual) { restart(); }
        }

        function start() {
            stop();
            timer = window.setInterval(function () {
                if (paused || document.hidden) { return; }
                index = (index + 1) % slides.length;
                paint(true);
            }, DELAY);
        }

        function stop() { if (timer) { window.clearInterval(timer); timer = null; } }
        function restart() { stop(); start(); }

        // In RTL the "next" arrow points left and advances the same way round.
        if (prev) { prev.addEventListener('click', function () { go(rtl() ? 1 : -1, true); }); }
        if (next) { next.addEventListener('click', function () { go(rtl() ? -1 : 1, true); }); }

        root.addEventListener('mouseenter', function () { paused = true; });
        root.addEventListener('mouseleave', function () { paused = false; });
        root.addEventListener('focusin', function () { paused = true; });
        root.addEventListener('focusout', function () { paused = false; });

        root.addEventListener('keydown', function (event) {
            if (event.key === 'ArrowRight') { go(rtl() ? -1 : 1, true); event.preventDefault(); }
            if (event.key === 'ArrowLeft') { go(rtl() ? 1 : -1, true); event.preventDefault(); }
        });

        window.addEventListener('resize', function () { paint(false); });

        paint(false);
        start();
    }

    function init() {
        each(document.querySelectorAll('[data-carousel]'), initCarousel);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
