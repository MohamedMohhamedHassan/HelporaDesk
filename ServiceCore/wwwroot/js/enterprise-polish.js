(function () {
    'use strict';

    var prefersReducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    function initLazyImages() {
        document.querySelectorAll('img:not([loading])').forEach(function (img) {
            if (!img.closest('.sidebar') && !img.classList.contains('brand__logo')) {
                img.setAttribute('loading', 'lazy');
            }
            if (!img.hasAttribute('decoding')) {
                img.setAttribute('decoding', 'async');
            }
        });

        document.querySelectorAll('img[loading="lazy"]').forEach(function (img) {
            if (img.complete) {
                img.classList.add('sc-loaded');
            } else {
                img.addEventListener('load', function () {
                    img.classList.add('sc-loaded');
                }, { once: true });
            }
        });
    }

    function initNavMicroInteractions() {
        if (prefersReducedMotion) return;

        document.querySelectorAll('.nav-item, .nav-sub-item').forEach(function (item) {
            item.addEventListener('mouseenter', function () {
                var icon = item.querySelector('i');
                if (icon) icon.style.transform = 'scale(1.08)';
            });
            item.addEventListener('mouseleave', function () {
                var icon = item.querySelector('i');
                if (icon) icon.style.transform = '';
            });
        });
    }

    function initTableRowFocus() {
        document.querySelectorAll('.table tbody tr').forEach(function (row) {
            if (!row.querySelector('a, button')) return;
            row.setAttribute('tabindex', '0');
            row.addEventListener('keydown', function (e) {
                if (e.key === 'Enter' || e.key === ' ') {
                    var link = row.querySelector('a:not(.btn), button:not([disabled])');
                    if (link) {
                        e.preventDefault();
                        link.click();
                    }
                }
            });
        });
    }

    function initScrollReveal() {
        if (prefersReducedMotion || !('IntersectionObserver' in window)) return;

        var targets = document.querySelectorAll('.card-metric, .row.g-4 > [class*="col"] > .card, .content > .container > .row > [class*="col"]');
        if (!targets.length) return;

        targets.forEach(function (el) {
            el.classList.add('sc-reveal');
        });

        var observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting) {
                    entry.target.classList.add('sc-revealed');
                    observer.unobserve(entry.target);
                }
            });
        }, { rootMargin: '0px 0px -40px 0px', threshold: 0.08 });

        targets.forEach(function (el) {
            observer.observe(el);
        });
    }

    function initMetricCountUp() {
        if (prefersReducedMotion) return;

        document.querySelectorAll('.card-metric .h3:not([id]), .card-metric .fs-5:not([id])').forEach(function (el) {
            var raw = (el.textContent || '').trim();
            var match = raw.match(/^([\d,.]+)(%?)$/);
            if (!match) return;

            var suffix = match[2] || '';
            var target = parseFloat(match[1].replace(/,/g, ''));
            if (isNaN(target) || target > 99999) return;

            var start = 0;
            var duration = 600;
            var startTime = null;

            function step(ts) {
                if (!startTime) startTime = ts;
                var progress = Math.min((ts - startTime) / duration, 1);
                var eased = 1 - Math.pow(1 - progress, 3);
                var current = start + (target - start) * eased;
                var display = suffix === '%'
                    ? current.toFixed(1) + '%'
                    : (Number.isInteger(target) ? Math.round(current) : current.toFixed(1));
                el.textContent = display;
                if (progress < 1) requestAnimationFrame(step);
            }

            el.textContent = suffix === '%' ? '0.0%' : '0';
            requestAnimationFrame(step);
        });
    }

    function initDropdownAria() {
        document.querySelectorAll('[data-bs-toggle="dropdown"]').forEach(function (btn) {
            btn.addEventListener('shown.bs.dropdown', function () {
                btn.setAttribute('aria-expanded', 'true');
            });
            btn.addEventListener('hidden.bs.dropdown', function () {
                btn.setAttribute('aria-expanded', 'false');
            });
        });
    }

    function showContentSkeleton() {
        document.body.classList.add('sc-page-loading');
    }

    function hideContentSkeleton() {
        document.body.classList.remove('sc-page-loading');
    }

    function initSidebarToggle() {
        var toggle = document.getElementById('sidebarToggleMobile');
        var appShell = document.querySelector('.app-shell');
        var sidebar = document.querySelector('.sidebar');
        var backdrop = document.getElementById('sidebarBackdrop');

        if (!toggle || !appShell || !sidebar) return;

        function isDesktop() {
            return window.innerWidth > 991;
        }

        function updateToggleUi() {
            var mobileOpen = sidebar.classList.contains('show');
            var desktopCollapsed = appShell.classList.contains('sidebar-collapsed');
            var icon = toggle.querySelector('i');

            if (isDesktop()) {
                toggle.setAttribute('aria-expanded', desktopCollapsed ? 'false' : 'true');
                toggle.setAttribute('aria-label', desktopCollapsed ? 'Expand navigation menu' : 'Collapse navigation menu');
                toggle.classList.toggle('is-active', !desktopCollapsed);
                if (icon) icon.className = 'bi bi-list fs-4';
            } else {
                toggle.setAttribute('aria-expanded', mobileOpen ? 'true' : 'false');
                toggle.setAttribute('aria-label', mobileOpen ? 'Close navigation menu' : 'Open navigation menu');
                toggle.classList.toggle('is-active', mobileOpen);
                if (icon) icon.className = mobileOpen ? 'bi bi-x-lg fs-4' : 'bi bi-list fs-4';
            }
        }

        function setMobileOpen(open) {
            sidebar.classList.toggle('show', open);
            if (backdrop) backdrop.classList.toggle('show', open);
            document.body.style.overflow = open ? 'hidden' : '';
            updateToggleUi();
        }

        function setDesktopCollapsed(collapsed) {
            appShell.classList.toggle('sidebar-collapsed', collapsed);
            localStorage.setItem('sidebarCollapsed', collapsed ? 'true' : 'false');
            updateToggleUi();
        }

        if (isDesktop() && localStorage.getItem('sidebarCollapsed') === 'true') {
            appShell.classList.add('sidebar-collapsed');
        }

        document.querySelectorAll('.sidebar .nav-item, .sidebar .nav-sub-item').forEach(function (link) {
            var label = link.querySelector('span');
            if (label && label.textContent.trim()) {
                link.setAttribute('title', label.textContent.trim());
            }
        });

        toggle.addEventListener('click', function () {
            if (isDesktop()) {
                setDesktopCollapsed(!appShell.classList.contains('sidebar-collapsed'));
            } else {
                setMobileOpen(!sidebar.classList.contains('show'));
            }
        });

        if (backdrop) {
            backdrop.addEventListener('click', function () {
                setMobileOpen(false);
            });
        }

        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape') {
                if (!isDesktop() && sidebar.classList.contains('show')) {
                    setMobileOpen(false);
                    toggle.focus();
                }
            }
        });

        document.querySelectorAll('.sidebar .nav-item, .sidebar .nav-sub-item').forEach(function (link) {
            link.addEventListener('click', function () {
                if (!isDesktop()) {
                    setMobileOpen(false);
                }
            });
        });

        window.addEventListener('resize', function () {
            if (isDesktop()) {
                setMobileOpen(false);
            } else {
                appShell.classList.remove('sidebar-collapsed');
            }
            updateToggleUi();
        });

        updateToggleUi();
    }

    function initSearchShortcut() {
        var search = document.querySelector('.topbar__search input[type="search"]');
        if (!search) return;

        document.addEventListener('keydown', function (e) {
            if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
                e.preventDefault();
                search.focus();
            }
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        initLazyImages();
        initNavMicroInteractions();
        initTableRowFocus();
        initScrollReveal();
        initMetricCountUp();
        initDropdownAria();
        initSidebarToggle();
        initSearchShortcut();
        hideContentSkeleton();
    });

    window.scEnterprisePolish = {
        showSkeleton: showContentSkeleton,
        hideSkeleton: hideContentSkeleton
    };
})();
