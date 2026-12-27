// Dark mode toggle: remembers the choice and applies it to every page.
(function () {
    var KEY = 'gms-theme';

    function stored() {
        try { return localStorage.getItem(KEY); } catch (e) { return null; }
    }

    function apply(theme) {
        var root = document.documentElement;
        if (theme === 'dark') {
            root.setAttribute('data-bs-theme', 'dark');
        } else {
            root.removeAttribute('data-bs-theme');
        }
        var icons = document.querySelectorAll('.theme-toggle i');
        for (var i = 0; i < icons.length; i++) {
            icons[i].className = theme === 'dark' ? 'bi bi-sun-fill' : 'bi bi-moon-stars-fill';
        }
        var btns = document.querySelectorAll('.theme-toggle');
        for (var j = 0; j < btns.length; j++) {
            btns[j].setAttribute('aria-pressed', theme === 'dark' ? 'true' : 'false');
        }
    }

    function current() {
        return document.documentElement.getAttribute('data-bs-theme') === 'dark' ? 'dark' : 'light';
    }

    window.gmsToggleTheme = function () {
        var next = current() === 'dark' ? 'light' : 'dark';
        try { localStorage.setItem(KEY, next); } catch (e) { }
        apply(next);
    };

    document.addEventListener('DOMContentLoaded', function () { apply(current()); });
    apply(current());
})();
