(function () {
    'use strict';

    const containerSelector = '#ajax-page';
    const loadingClass = 'ajax-loading';
    const noAjaxSelector = '[data-no-ajax], [target="_blank"], [download]';

    function isInternalUrl(url) {
        try {
            const u = new URL(url, window.location.href);
            return u.origin === window.location.origin;
        } catch {
            return false;
        }
    }

    function shouldSkipUrl(url) {
        if (!url) return true;
        const lower = url.toLowerCase();
        return lower.includes('/admin/exportreport') ||
            lower.includes('/account/logout') ||
            lower.endsWith('.pdf') || lower.endsWith('.xlsx') || lower.endsWith('.docx') ||
            lower.endsWith('.zip') || lower.endsWith('.rar') || lower.endsWith('.jpg') ||
            lower.endsWith('.jpeg') || lower.endsWith('.png') || lower.endsWith('.webp');
    }

    function showLoading() {
        document.body.classList.add(loadingClass);
        let bar = document.querySelector('.ajax-topbar');
        if (!bar) {
            bar = document.createElement('div');
            bar.className = 'ajax-topbar';
            document.body.appendChild(bar);
        }
    }

    function hideLoading() {
        document.body.classList.remove(loadingClass);
    }

    function toast(message, type) {
        let box = document.querySelector('.ajax-toast-wrap');
        if (!box) {
            box = document.createElement('div');
            box.className = 'ajax-toast-wrap';
            document.body.appendChild(box);
        }
        const item = document.createElement('div');
        item.className = 'ajax-toast ' + (type || 'success');
        item.textContent = message;
        box.appendChild(item);
        setTimeout(() => item.classList.add('show'), 20);
        setTimeout(() => {
            item.classList.remove('show');
            setTimeout(() => item.remove(), 250);
        }, 2300);
    }

    function runScripts(rootDoc, newContainer) {
        const scripts = [];
        const seen = new Set();

        function addScript(oldScript) {
            const src = (oldScript.getAttribute('src') || '').toLowerCase();
            if (src.includes('ajax-navigation.js') || src.includes('jquery') || src.includes('bootstrap')) return;
            const key = src || oldScript.textContent.trim();
            if (seen.has(key)) return;
            seen.add(key);
            scripts.push(oldScript);
        }

        newContainer.querySelectorAll('script').forEach(addScript);
        rootDoc.body.querySelectorAll('script').forEach(addScript);

        scripts.forEach(oldScript => {
            const script = document.createElement('script');
            Array.from(oldScript.attributes).forEach(attr => script.setAttribute(attr.name, attr.value));
            script.textContent = oldScript.textContent;
            document.body.appendChild(script);
            setTimeout(() => script.remove(), 0);
        });
    }



    function normalizeHref(href) {
        try {
            const u = new URL(href, window.location.href);
            u.hash = '';
            return u.href;
        } catch {
            return href || '';
        }
    }

    function ensureStyle(href) {
        const key = normalizeHref(href);
        const exists = Array.from(document.querySelectorAll('link[rel="stylesheet"][href]'))
            .some(link => normalizeHref(link.getAttribute('href')) === key);

        if (exists) return Promise.resolve();

        return new Promise(resolve => {
            const link = document.createElement('link');
            link.rel = 'stylesheet';
            link.href = href;
            link.onload = resolve;
            link.onerror = resolve;
            document.head.appendChild(link);
        });
    }

    async function syncStyles(doc, url) {
        const tasks = [];
        const existing = new Set(
            Array.from(document.querySelectorAll('link[rel="stylesheet"][href]'))
                .map(link => normalizeHref(link.getAttribute('href')))
        );

        doc.querySelectorAll('link[rel="stylesheet"][href]').forEach(link => {
            const href = link.getAttribute('href');
            const key = normalizeHref(href);
            if (!href || existing.has(key)) return;

            tasks.push(new Promise(resolve => {
                const newLink = document.createElement('link');
                Array.from(link.attributes).forEach(attr => newLink.setAttribute(attr.name, attr.value));
                newLink.onload = resolve;
                newLink.onerror = resolve;
                document.head.appendChild(newLink);
            }));
            existing.add(key);
        });

        const path = new URL(url || window.location.href, window.location.href).pathname.toLowerCase();
        const routeStyles = [
            [/^\/admin\/createcategory/, '/css/admin-category.css'],
            [/^\/admin\/createbrand/, '/css/admin-brand-form.css'],
            [/^\/admin\/createproduct/, '/css/admin-product-form-new.css'],
            [/^\/admin\/editproduct/, '/css/admin-product-form-new.css'],
            [/^\/admin\/products/, '/css/admin-products.css'],
            [/^\/admin\/orders/, '/css/admin-orders.css'],
            [/^\/admin\/createorder/, '/css/admin-create-order.css'],
            [/^\/admin\/users/, '/css/admin-users.css'],
            [/^\/admin\/createuser/, '/css/admin-create-user.css'],
            [/^\/admin\/settings/, '/css/admin-settings-advanced.css'],
            [/^\/product\/detail/, '/css/product-detail.css'],
            [/^\/product/, '/css/product-shop.css'],
            [/^\/cart/, '/css/cart-page.css'],
            [/^\/checkout/, '/css/checkout.css'],
            [/^\/brand/, '/css/brand-page.css?v=99'],
            [/^\/blog/, '/css/blog-page.css'],
            [/^\/account\/profile/, '/css/profile.css'],
            [/^\/account\/address/, '/css/account-address.css'],
            [/^\/account\/orderhistory/, '/css/order-history.css'],
            [/^\/account\/login/, '/css/login.css'],
            [/^\/account\/register/, '/css/register.css']
        ];

        routeStyles.forEach(([regex, href]) => {
            if (regex.test(path)) tasks.push(ensureStyle(href));
        });

        await Promise.all(tasks);
    }

    function isDifferentLayout(doc) {
        const currentIsAdmin = document.body.classList.contains('admin-body');
        const nextIsAdmin = doc.body && doc.body.classList.contains('admin-body');
        return currentIsAdmin !== nextIsAdmin;
    }

    function updatePieces(doc) {
        const oldTitle = document.querySelector('title');
        const newTitle = doc.querySelector('title');
        if (oldTitle && newTitle) oldTitle.textContent = newTitle.textContent;

        const oldHeaderIcons = document.querySelector('.header-icons');
        const newHeaderIcons = doc.querySelector('.header-icons');
        if (oldHeaderIcons && newHeaderIcons) oldHeaderIcons.innerHTML = newHeaderIcons.innerHTML;

        const oldAdminNav = document.querySelector('.admin-nav');
        const newAdminNav = doc.querySelector('.admin-nav');
        if (oldAdminNav && newAdminNav) oldAdminNav.innerHTML = newAdminNav.innerHTML;

        const oldHeaderUser = document.querySelector('.header-user');
        const newHeaderUser = doc.querySelector('.header-user');
        if (oldHeaderUser && newHeaderUser) oldHeaderUser.innerHTML = newHeaderUser.innerHTML;
    }

    async function loadPage(url, options) {
        if (!isInternalUrl(url) || shouldSkipUrl(url)) {
            window.location.href = url;
            return;
        }

        const push = !options || options.push !== false;
        showLoading();
        try {
            const response = await fetch(url, {
                method: 'GET',
                headers: {
                    'X-Requested-With': 'XMLHttpRequest',
                    'Accept': 'text/html,application/xhtml+xml'
                },
                credentials: 'same-origin'
            });

            if (!response.ok) throw new Error('Không tải được trang.');
            const html = await response.text();
            const doc = new DOMParser().parseFromString(html, 'text/html');

            if (isDifferentLayout(doc)) {
                window.location.href = response.url || url;
                return;
            }

            await syncStyles(doc, response.url || url);
            const newContainer = doc.querySelector(containerSelector) || doc.querySelector('.admin-content') || doc.body;
            const oldContainer = document.querySelector(containerSelector);

            if (!oldContainer || !newContainer) {
                window.location.href = response.url || url;
                return;
            }

            oldContainer.innerHTML = newContainer.innerHTML;
            updatePieces(doc);
            runScripts(doc, oldContainer);

            if (push) history.pushState({ ajax: true }, '', response.url || url);
            window.scrollTo({ top: 0, behavior: 'smooth' });
        } catch (err) {
            console.error(err);
            toast('Có lỗi khi tải trang, đang mở lại trang...', 'error');
            setTimeout(() => window.location.href = url, 500);
        } finally {
            hideLoading();
        }
    }

    async function submitForm(form, submitter) {
        if (!form || form.matches('[data-no-ajax]')) {
            if (form) nativeSubmit.call(form);
            return;
        }

        const method = (form.getAttribute('method') || 'get').toUpperCase();
        const action = submitter?.getAttribute('formaction') || form.getAttribute('action') || window.location.href;
        const url = new URL(action, window.location.href);

        if (!isInternalUrl(url.href) || shouldSkipUrl(url.href)) {
            nativeSubmit.call(form);
            return;
        }

        if (method === 'GET') {
            const data = new FormData(form);
            if (submitter && submitter.name) data.append(submitter.name, submitter.value);
            const params = new URLSearchParams();
            data.forEach((v, k) => { if (v !== null && v !== '') params.append(k, v); });
            url.search = params.toString();
            await loadPage(url.href);
            return;
        }

        showLoading();
        try {
            const body = new FormData(form);
            if (submitter && submitter.name) body.append(submitter.name, submitter.value);

            const response = await fetch(url.href, {
                method: method,
                body: body,
                headers: {
                    'X-Requested-With': 'XMLHttpRequest',
                    'Accept': 'text/html,application/xhtml+xml'
                },
                credentials: 'same-origin'
            });

            if (!response.ok) throw new Error('Lưu dữ liệu thất bại.');

            const contentType = response.headers.get('content-type') || '';
            if (!contentType.includes('text/html')) {
                toast('Đã xử lý thành công.', 'success');
                return;
            }

            const html = await response.text();
            const doc = new DOMParser().parseFromString(html, 'text/html');

            if (isDifferentLayout(doc)) {
                window.location.href = response.url || url.href;
                return;
            }

            await syncStyles(doc, response.url || url);
            const newContainer = doc.querySelector(containerSelector) || doc.querySelector('.admin-content') || doc.body;
            const oldContainer = document.querySelector(containerSelector);

            if (oldContainer && newContainer) {
                oldContainer.innerHTML = newContainer.innerHTML;
                updatePieces(doc);
                runScripts(doc, oldContainer);
                history.replaceState({ ajax: true }, '', response.url || url.href);
                window.scrollTo({ top: 0, behavior: 'smooth' });
                toast('Đã xử lý thành công.', 'success');
            } else {
                window.location.href = response.url || url.href;
            }
        } catch (err) {
            console.error(err);
            toast('Có lỗi, vui lòng kiểm tra lại dữ liệu.', 'error');
        } finally {
            hideLoading();
        }
    }

    document.addEventListener('click', function (e) {
        const link = e.target.closest('a[href]');
        if (!link || link.matches(noAjaxSelector)) return;
        const href = link.getAttribute('href');
        if (!href || href.startsWith('#') || href.startsWith('javascript:') || href.startsWith('mailto:') || href.startsWith('tel:')) return;
        if (e.ctrlKey || e.metaKey || e.shiftKey || e.altKey || e.button !== 0) return;
        if (!isInternalUrl(link.href) || shouldSkipUrl(link.href)) return;

        e.preventDefault();
        loadPage(link.href);
    });

    document.addEventListener('submit', function (e) {
        const form = e.target;
        if (!(form instanceof HTMLFormElement)) return;
        if (form.matches('[data-no-ajax]')) return;
        e.preventDefault();
        submitForm(form, e.submitter);
    }, true);

    document.addEventListener('change', function (e) {
        const el = e.target;
        if (!el.matches('select[data-ajax-auto], input[data-ajax-auto]')) return;
        if (el.form) submitForm(el.form);
    });

    const nativeSubmit = HTMLFormElement.prototype.submit;
    HTMLFormElement.prototype.submit = function () {
        if (this.matches('[data-no-ajax]')) return nativeSubmit.call(this);
        submitForm(this);
    };

    window.addEventListener('popstate', function () {
        loadPage(window.location.href, { push: false });
    });
})();
