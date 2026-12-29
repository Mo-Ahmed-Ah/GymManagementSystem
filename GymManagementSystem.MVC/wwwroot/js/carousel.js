// The workouts carousel: one centred card, the neighbours lower and faded,
// arrows, and an autoplay that yields to the person using it.
//
// It runs on a ring. The real cards are copied once on each side, so there is
// always a card waiting in the direction you are moving; when the ring crosses
// from the last real card into the copy of the first, or the other way round,
// the track jumps silently to the real one at the same place on screen. The
// movement never reverses and nothing flashes at the seam.
(function () {
    'use strict';

    function each(list, fn) { for (var i = 0; i < list.length; i++) { fn(list[i], i); } }

    function initCarousel(root) {
        var track = root.querySelector('[data-carousel-track]');
        var originals = root.querySelectorAll('[data-slide]:not([data-clone])');
        var prev = root.querySelector('[data-carousel-prev]');
        var next = root.querySelector('[data-carousel-next]');
        if (!track || originals.length === 0) { return; }

        var count = originals.length;
        var slides;

        // One full copy of the set on each side of the real cards. Two cards or
        // more always exist in the direction of travel, whatever the width.
        function buildRing() {
            var head = document.createDocumentFragment();
            var tail = document.createDocumentFragment();
            each(originals, function (slide) {
                var before = slide.cloneNode(true);
                var after = slide.cloneNode(true);
                each([before, after], function (copy) {
                    copy.setAttribute('data-clone', '');
                    copy.setAttribute('aria-hidden', 'true');
                    each(copy.querySelectorAll('a, button, input, select, textarea'), function (control) {
                        control.setAttribute('tabindex', '-1');
                    });
                });
                head.appendChild(before);
                tail.appendChild(after);
            });
            track.insertBefore(head, track.firstChild);
            track.appendChild(tail);
            slides = track.querySelectorAll('[data-slide]');
        }

        buildRing();

        var index = count;          // first real card
        var timer = null;
        var paused = false;
        var settleTimer = null;
        var movingUntil = 0;
        var DELAY = 5500;
        var MOVE = 600;

        function rtl() {
            return getComputedStyle(document.documentElement).direction === 'rtl';
        }

        function metrics() {
            var slide = slides[0];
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
            track.style.transition = animate ? 'transform ' + MOVE + 'ms cubic-bezier(.2,.7,.2,1)' : 'none';
            track.style.transform = 'translate3d(' + (sign * offset).toFixed(2) + 'px,0,0)';

            each(slides, function (slide, i) {
                slide.classList.toggle('is-active', i === index);
                slide.classList.toggle('is-near', Math.abs(i - index) === 1);
                slide.setAttribute('aria-hidden', i === index ? 'false' : 'true');
            });
        }

        // Put the ring back on the real card that sits at the same spot on
        // screen, without animating. The modulo keeps this right however far
        // a burst of clicks has pushed the index, so the track can never run
        // off the end of the copies and leave an empty strip.
        function rebase() {
            var canonical = count + (((index % count) + count) % count);
            if (canonical !== index) { index = canonical; paint(false); }
        }

        function settle() {
            if (settleTimer) { window.clearTimeout(settleTimer); settleTimer = null; }
            if (Date.now() < movingUntil) { return; }   // still travelling; the next end settles it
            rebase();
        }

        function go(step, manual) {
            settle();
            index += step;
            // A burst of clicks can outrun the animation; land on the matching
            // real card before painting so the strip is never empty.
            if (index < 0 || index >= count * 3) { rebase(); }
            paint(true);
            movingUntil = Date.now() + MOVE;
            settleTimer = window.setTimeout(settle, MOVE + 40);
            if (manual) { restart(); }
        }

        function start() {
            stop();
            timer = window.setInterval(function () {
                if (paused || document.hidden) { return; }
                go(1, false);
            }, DELAY);
        }

        function stop() { if (timer) { window.clearInterval(timer); timer = null; } }
        function restart() { stop(); start(); }

        track.addEventListener('transitionend', function (event) {
            if (event.propertyName === 'transform') { settle(); }
        });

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
