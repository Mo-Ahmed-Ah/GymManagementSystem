// Round two motion: blocks animate in as they reach the viewport, dashboard
// numbers count up, and a hairline tracks how far down the page you are.
// Nothing here hides content: the page reads normally with the script off,
// and everything stands still when the person asks for reduced motion.
(function () {
    'use strict';

    var root = document.documentElement;

    function each(list, fn) {
        for (var i = 0; i < list.length; i++) { fn(list[i], i); }
    }

    function prefersReduced() {
        return !!(window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches);
    }

    // ---- scroll progress hairline ----
    function initProgress() {
        var bar = document.getElementById('gmsProgress');
        if (!bar) {
            bar = document.createElement('div');
            bar.id = 'gmsProgress';
            bar.setAttribute('aria-hidden', 'true');
            document.body.appendChild(bar);
        }
        var ticking = false;
        function paint() {
            var doc = document.documentElement;
            var max = doc.scrollHeight - window.innerHeight;
            var pct = max > 0 ? Math.min(1, Math.max(0, window.scrollY / max)) : 0;
            bar.style.width = (pct * 100).toFixed(2) + '%';
            ticking = false;
        }
        window.addEventListener('scroll', function () {
            if (!ticking) { ticking = true; window.requestAnimationFrame(paint); }
        }, { passive: true });
        window.addEventListener('resize', paint);
        paint();
    }

    // ---- counting numbers ----
    function countUp(el) {
        if (el.getAttribute('data-counted') === '1') { return; }
        var raw = (el.getAttribute('data-count-value') || el.textContent || '').trim();
        var match = raw.match(/-?\d+(?:[.,]\d+)?/);
        if (!match) { return; }
        var target = parseFloat(match[0].replace(',', ''));
        if (!isFinite(target) || Math.abs(target) < 1) { return; }
        el.setAttribute('data-counted', '1');
        var prefix = raw.slice(0, match.index);
        var suffix = raw.slice(match.index + match[0].length);
        var decimals = (match[0].split(/[.,]/)[1] || '').length;
        var start = null;
        var duration = 900;

        function frame(now) {
            if (start === null) { start = now; }
            var t = Math.min(1, (now - start) / duration);
            var eased = 1 - Math.pow(1 - t, 3);
            var value = target * eased;
            el.textContent = prefix + (decimals ? value.toFixed(decimals) : Math.round(value).toString()) + suffix;
            if (t < 1) {
                window.requestAnimationFrame(frame);
            } else {
                el.textContent = raw;
            }
        }
        window.requestAnimationFrame(frame);
    }

    function initCounters() {
        var nodes = document.querySelectorAll('.stat-card .stat-number, [data-count]');
        each(nodes, function (el) {
            el.setAttribute('data-count-value', (el.textContent || '').trim());
            if (prefersReduced()) { return; }
            if (!('IntersectionObserver' in window)) { return; }
            var io = new IntersectionObserver(function (entries) {
                each(entries, function (entry) {
                    if (!entry.isIntersecting) { return; }
                    countUp(el);
                    io.unobserve(el);
                });
            }, { threshold: 0.35 });
            io.observe(el);
        });
    }

    // ---- reveals ----
    var REVEAL_SELECTORS = [
        { sel: '.gms-page-head', kind: 'fade', step: 0 },
        { sel: '.stat-card', kind: 'pop', step: 70 },
        { sel: 'main > section', kind: 'up', step: 0 },
        { sel: 'section.about .feature', kind: 'up', step: 80 },
        { sel: 'section.why-us .feature', kind: 'up', step: 90 },
        { sel: '.plan-card', kind: 'up', step: 80 },
        { sel: '.session-card', kind: 'up', step: 70 },
        { sel: '.card', kind: 'up', step: 55 },
        { sel: '.table tbody tr', kind: 'fade', step: 35 },
        { sel: '.empty-state', kind: 'fade', step: 0 },
        { sel: '.gms-error-card', kind: 'pop', step: 0 }
    ];

    function tagReveals() {
        each(REVEAL_SELECTORS, function (rule) {
            var nodes = document.querySelectorAll(rule.sel);
            each(nodes, function (el, index) {
                if (el.hasAttribute('data-reveal')) { return; }
                if (el.closest('.gms-scroll-row__track')) { return; }
                if (el.closest('.gms-marquee')) { return; }
                el.setAttribute('data-reveal', rule.kind);
                var delay = Math.min(index * rule.step, 420);
                if (delay) { el.style.setProperty('--r2-delay', delay + 'ms'); }
            });
        });
    }

    function initReveals() {
        var nodes = document.querySelectorAll('[data-reveal]');
        if (!nodes.length || prefersReduced()) { return; }

        var watched = [];
        function show(el) {
            if (el.classList.contains('is-in')) { return; }
            el.classList.add('is-in');
        }

        var io = null;
        if ('IntersectionObserver' in window) {
            io = new IntersectionObserver(function (entries) {
                each(entries, function (entry) {
                    if (!entry.isIntersecting) { return; }
                    show(entry.target);
                    io.unobserve(entry.target);
                });
            }, { threshold: 0.01, rootMargin: '0px 0px 10% 0px' });
            each(nodes, function (el) { io.observe(el); });
        }

        // A scroll check runs alongside the observer so a block still animates
        // in even where the observer stays quiet.
        var queued = false;
        function sweep() {
            queued = false;
            var left = document.querySelectorAll('[data-reveal]:not(.is-in)');
            each(left, function (el) {
                var box = el.getBoundingClientRect();
                if (box.top < window.innerHeight * 0.95 && box.bottom > 0) {
                    show(el);
                    if (io) { io.unobserve(el); }
                }
            });
        }
        window.addEventListener('scroll', function () {
            if (!queued) { queued = true; window.requestAnimationFrame(sweep); }
        }, { passive: true });
        window.addEventListener('resize', sweep);
        window.setTimeout(sweep, 120);
        window.setTimeout(sweep, 900);
    }

    function init() {
        if (!document.body) { return; }
        if (prefersReduced()) { root.classList.remove('r2-motion'); }
        tagReveals();
        initReveals();
        initCounters();
        initProgress();
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
