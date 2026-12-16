(() => {
    const root = new URL("../../", document.currentScript.src);
    if (!window.mduGraph?.length) return;
    let pickers = 0;
    document.querySelectorAll(".page-graph").forEach(mount);

    // A compact filter picker: the button shows the choice, and opening it gives a
    // search field over a list that narrows while typing. It scales to large sites
    // where a native menu would grow too long to scan.
    // The scope menu: a small icon button that opens a short list. The native select
    // stays as the state behind it, so the rest of the script reads one value.
    // A function declaration rather than a constant: the graphs mount before later constants exist.
    function scopeIcons() { return {
        site: "M10 3a7 7 0 1 0 0 14a7 7 0 1 0 0-14M3.5 10h13M10 3c2.4 2.2 2.4 11.8 0 14M10 3c-2.4 2.2-2.4 11.8 0 14",
        1: "M10 8.6a1.4 1.4 0 1 0 0 2.8a1.4 1.4 0 1 0 0-2.8M10 5a5 5 0 1 0 0 10a5 5 0 1 0 0-10",
        2: "M10 8.6a1.4 1.4 0 1 0 0 2.8a1.4 1.4 0 1 0 0-2.8M10 6a4 4 0 1 0 0 8a4 4 0 1 0 0-8M10 2.8a7.2 7.2 0 1 0 0 14.4a7.2 7.2 0 1 0 0-14.4",
        3: "M10 8.6a1.4 1.4 0 1 0 0 2.8a1.4 1.4 0 1 0 0-2.8M10 6.6a3.4 3.4 0 1 0 0 6.8a3.4 3.4 0 1 0 0-6.8M10 4.4a5.6 5.6 0 1 0 0 11.2a5.6 5.6 0 1 0 0-11.2M10 2.2a7.8 7.8 0 1 0 0 15.6a7.8 7.8 0 1 0 0-15.6"
    }; }
    function scopeIcon(value) {
        const ns = "http://www.w3.org/2000/svg";
        const svg = document.createElementNS(ns, "svg");
        for (const [k, v] of Object.entries({width:16, height:16, viewBox:"0 0 20 20", fill:"none", stroke:"currentColor",
            "stroke-width":1.5, "stroke-linecap":"round", "aria-hidden":"true"})) svg.setAttribute(k, v);
        const path = document.createElementNS(ns, "path");
        path.setAttribute("d", scopeIcons()[value]);
        svg.append(path);
        return svg;
    }
    function scopeMenu(select) {
        const root = document.createElement("div");
        root.className = "graph-scope-menu";
        const button = document.createElement("button");
        button.type = "button";
        button.className = "graph-scope-button graph-float";
        button.setAttribute("aria-haspopup", "listbox");
        button.setAttribute("aria-expanded", "false");
        const list = document.createElement("ul");
        list.className = "graph-scope-list";
        list.setAttribute("role", "listbox");
        list.setAttribute("aria-label", select.getAttribute("aria-label"));
        list.hidden = true;
        const items = [...select.options].map(option => {
            const item = document.createElement("li");
            item.setAttribute("role", "option");
            item.dataset.value = option.value;
            item.append(scopeIcon(option.value), option.textContent);
            item.onclick = () => choose(option.value);
            list.append(item);
            return item;
        });
        root.append(button, list);
        select.after(root);
        select.hidden = true;
        let active = 0;
        const mark = index => {
            active = (index + items.length) % items.length;
            items.forEach((item, i) => item.classList.toggle("active", i === active));
        };
        const close = refocus => {
            list.hidden = true;
            button.setAttribute("aria-expanded", "false");
            document.removeEventListener("pointerdown", outside, true);
            if (refocus) button.focus();
        };
        const outside = e => { if (!root.contains(e.target)) close(false); };
        const open = () => {
            list.hidden = false;
            button.setAttribute("aria-expanded", "true");
            mark(items.findIndex(item => item.dataset.value === select.value));
            document.addEventListener("pointerdown", outside, true);
        };
        function choose(value) {
            close(true);
            if (select.value === value) return;
            select.value = value;
            select.dispatchEvent(new Event("change"));
        }
        button.onclick = () => list.hidden ? open() : close(true);
        root.onkeydown = e => {
            if (list.hidden) {
                if (e.key === "ArrowDown" || e.key === "ArrowUp") { e.preventDefault(); open(); }
                return;
            }
            if (e.key === "ArrowDown" || e.key === "ArrowUp") { e.preventDefault(); mark(active + (e.key === "ArrowDown" ? 1 : -1)); }
            else if (e.key === "Enter" || e.key === " ") { e.preventDefault(); choose(items[active].dataset.value); }
            else if (e.key === "Escape") { e.preventDefault(); e.stopPropagation(); close(true); }
            else if (e.key === "Tab") close(false);
        };
        return function sync() {
            const option = select.selectedOptions[0];
            button.replaceChildren(scopeIcon(select.value));
            button.title = option.textContent;
            button.setAttribute("aria-label", `${select.getAttribute("aria-label")}: ${option.textContent}`);
            root.classList.toggle("narrowed", select.value !== "site");
            items.forEach(item => item.setAttribute("aria-selected", item.dataset.value === select.value));
        };
    }
    function picker(root) {
        const id = "graph-picker-" + ++pickers;
        const button = document.createElement("button");
        button.type = "button";
        button.className = "graph-picker-button";
        button.setAttribute("aria-haspopup", "listbox");
        button.setAttribute("aria-expanded", "false");
        const text = document.createElement("span");
        // A picker with an icon shows only the icon; its choice is in the tooltip.
        if (root.dataset.icon) {
            const ns = "http://www.w3.org/2000/svg";
            const icon = document.createElementNS(ns, "svg");
            for (const [k, v] of Object.entries({width:16, height:16, viewBox:"0 0 20 20", fill:"none", stroke:"currentColor",
                "stroke-width":1.6, "stroke-linejoin":"round", "aria-hidden":"true"})) icon.setAttribute(k, v);
            const path = document.createElementNS(ns, "path");
            path.setAttribute("d", root.dataset.icon);
            icon.append(path);
            button.append(icon);
        }
        button.append(text);
        const panel = document.createElement("div");
        panel.className = "graph-picker-panel";
        panel.hidden = true;
        const input = document.createElement("input");
        input.type = "search";
        input.autocomplete = "off";
        input.placeholder = root.dataset.placeholder;
        input.setAttribute("role", "combobox");
        input.setAttribute("aria-label", root.dataset.label);
        input.setAttribute("aria-autocomplete", "list");
        input.setAttribute("aria-expanded", "true");
        input.setAttribute("aria-controls", id);
        const list = document.createElement("ul");
        list.id = id;
        list.setAttribute("role", "listbox");
        list.setAttribute("aria-label", root.dataset.label);
        panel.append(input, list);
        root.append(button, panel);
        let items = [], value = null, shown = [], active = 0;
        const api = {
            onchange: null,
            set items(next) { items = next; },
            get value() { return value; },
            set value(next) {
                value = next;
                const item = items.find(entry => entry.value === next);
                text.textContent = item?.label ?? "";
                button.title = item ? item.label + (item.hint ? " · " + item.hint : "") : "";
                button.setAttribute("aria-label", `${root.dataset.label}: ${item?.label ?? ""}`);
                root.classList.toggle("chosen", Boolean(next));
            },
            set hidden(next) { root.hidden = next; },
            focus: options => button.focus(options)
        };
        function show() {
            const query = input.value.trim().toLowerCase();
            const matches = items.filter(item => !query ||
                (item.label + " " + (item.hint ?? "")).toLowerCase().includes(query));
            // Long lists stop at a few hundred entries; the chosen one always stays in.
            shown = matches.slice(0, 300);
            const chosen = matches.find(item => item.value === value);
            if (chosen && !shown.includes(chosen)) shown.unshift(chosen);
            active = query ? 0 : Math.max(0, shown.findIndex(item => item.value === value));
            list.replaceChildren(...shown.map((item, i) => {
                const option = document.createElement("li");
                option.id = `${id}-${i}`;
                option.setAttribute("role", "option");
                option.setAttribute("aria-selected", item.value === value);
                option.append(item.label);
                if (item.hint) {
                    const hint = document.createElement("small");
                    hint.textContent = item.hint;
                    option.append(hint);
                }
                option.onpointerdown = e => e.preventDefault();
                option.onclick = () => choose(item);
                return option;
            }));
            if (!shown.length || matches.length > shown.length) {
                const note = document.createElement("li");
                note.className = "graph-picker-empty";
                note.textContent = shown.length ? `${matches.length - shown.length} more · type to narrow the list` : "No matches";
                list.append(note);
            }
            mark();
        }
        function mark() {
            [...list.children].forEach((option, i) => option.classList.toggle("active", i === active && shown.length > 0));
            const option = shown.length ? list.children[active] : null;
            if (option) {
                input.setAttribute("aria-activedescendant", option.id);
                option.scrollIntoView({block:"nearest"});
            } else input.removeAttribute("aria-activedescendant");
        }
        function outside(e) { if (!root.contains(e.target)) close(false); }
        function open() {
            panel.hidden = false;
            button.setAttribute("aria-expanded", "true");
            input.value = "";
            show();
            input.focus();
            document.addEventListener("pointerdown", outside, true);
        }
        function close(refocus) {
            panel.hidden = true;
            button.setAttribute("aria-expanded", "false");
            document.removeEventListener("pointerdown", outside, true);
            if (refocus) button.focus();
        }
        function choose(item) {
            close(true);
            if (item.value === value) return;
            api.value = item.value;
            api.onchange?.();
        }
        button.onclick = () => panel.hidden ? open() : close(true);
        input.oninput = show;
        input.onkeydown = e => {
            if (e.key === "ArrowDown") active = Math.min(shown.length-1, active+1);
            else if (e.key === "ArrowUp") active = Math.max(0, active-1);
            else if (e.key === "Home" && e.altKey) active = 0;
            else if (e.key === "Enter") { if (shown[active]) choose(shown[active]); }
            else if (e.key === "Escape") { e.stopPropagation(); close(true); }
            else if (e.key === "Tab") return close(false);
            else return;
            e.preventDefault();
            mark();
        };
        return api;
    }

    function mount(host, instance) {
        const svg = host.querySelector(".graph-canvas");
        const select = picker(host.querySelector(".graph-page"));
        const detail = host.querySelector(".graph-detail");
        const control = name => host.querySelector(".graph-" + name);
        const [back, depth, pan, minus, plus, fit, expand] =
            ["back", "depth", "pan", "zoom-out", "zoom-in", "fit", "expand"].map(control);
        const pages = window.mduGraph.map(page => ({
            ...page, href: new URL(page.url, root), neighbors: new Set()
        }));
        const byUrl = new Map(pages.map(page => [page.url, page]));
        // Use the same symbols in the key and the plot, independently of color.
        const symbols = [
            "M-7 0a7 7 0 1 0 14 0a7 7 0 1 0-14 0",
            "M0-9 9 0 0 9-9 0Z",
            "M-7-7H7V7H-7Z",
            "M0-9 8 6H-8Z",
            "M-8 0-4-7H4L8 0 4 7H-4Z",
            "M-3-8H3V-3H8V3H3V8H-3V3H-8V-3H-3Z"
        ];
        const sections = [...new Set(pages.map(p => p.section))].sort();
        for (const page of pages) page.sectionIndex = sections.indexOf(page.section);
        const legend = host.querySelector(".graph-legend");
        function marker(parent, index) {
            return element("path", parent, {d:symbols[index % symbols.length],
                class:"graph-symbol group-" + (index % 8)});
        }
        let highlighted = null;
        // With many groups, the largest stay as chips and the rest wait behind a
        // "more" chip with a filter, so the legend never becomes a wall of buttons.
        const chipLimit = 6;
        let pinnedGroup = null;
        function showGroups(nodes, choose) {
            legend.replaceChildren();
            const counts = new Map();
            for (const p of nodes) counts.set(p.sectionIndex, (counts.get(p.sectionIndex) || 0) + 1);
            if (!counts.has(highlighted)) highlighted = null;
            // A single group has nothing to tell apart, so its legend stays away.
            legend.hidden = counts.size < 2;
            if (legend.hidden) return;
            const ranked = [...counts.keys()].sort((a,b) => counts.get(b)-counts.get(a) || a-b);
            const shownGroups = new Set(ranked.length > chipLimit ? ranked.slice(0, chipLimit-1) : ranked);
            for (const index of [current.sectionIndex, highlighted, pinnedGroup])
                if (counts.has(index)) shownGroups.add(index);
            const chip = (section, index) => {
                const item = document.createElement("button");
                item.className = "group-" + index%8;
                if (index === current.sectionIndex) item.setAttribute("aria-current", "true");
                item.type = "button";
                item.dataset.index = index;
                item.setAttribute("aria-label", (section ?? "Site root") + ", " + counts.get(index) + (counts.get(index) === 1 ? " page" : " pages"));
                item.onclick = () => choose(index);
                const icon = element("svg", item, {viewBox:"-10 -10 20 20", width:15, height:15, "aria-hidden":true});
                marker(icon, index);
                item.append(section ?? "Site root");
                const count = document.createElement("small");
                count.textContent = counts.get(index);
                item.append(count);
                return item;
            };
            sections.forEach((section, index) => {
                if (shownGroups.has(index)) legend.append(chip(section, index));
            });
            const rest = sections.map((section, index) => ({section, index})).filter(({index}) => counts.has(index) && !shownGroups.has(index));
            if (!rest.length) return;
            const more = document.createElement("div");
            more.className = "graph-more";
            const toggle = document.createElement("button");
            toggle.type = "button";
            toggle.className = "graph-more-toggle";
            toggle.textContent = `+${rest.length} more`;
            toggle.setAttribute("aria-expanded", "false");
            toggle.setAttribute("aria-label", `${rest.length} more groups`);
            const panel = document.createElement("div");
            panel.className = "graph-more-panel";
            panel.hidden = true;
            const filter = document.createElement("input");
            filter.type = "search";
            filter.placeholder = "Filter groups";
            filter.setAttribute("aria-label", "Filter groups");
            const list = document.createElement("div");
            list.className = "graph-more-list";
            const items = rest.map(({section, index}) => {
                const item = chip(section, index);
                item.onclick = () => {
                    close(false);
                    pinnedGroup = index;
                    showGroups(nodes, choose);
                    choose(index);
                    legend.querySelector(`[data-index="${index}"]`)?.focus();
                };
                return item;
            });
            list.append(...items);
            filter.oninput = () => {
                const query = filter.value.trim().toLowerCase();
                for (const item of items) item.hidden = Boolean(query) && !item.textContent.toLowerCase().includes(query);
            };
            panel.append(filter, list);
            more.append(toggle, panel);
            legend.append(more);
            const outside = e => { if (!more.contains(e.target)) close(false); };
            function close(refocus) {
                panel.hidden = true;
                toggle.setAttribute("aria-expanded", "false");
                document.removeEventListener("pointerdown", outside, true);
                if (refocus) toggle.focus();
            }
            toggle.onclick = () => {
                if (!panel.hidden) return close(true);
                panel.hidden = false;
                // Open under the chip, kept inside the legend's width.
                panel.style.left = Math.max(0, Math.min(toggle.offsetLeft, legend.clientWidth-panel.offsetWidth)) + "px";
                panel.style.top = toggle.offsetTop + toggle.offsetHeight + 6 + "px";
                toggle.setAttribute("aria-expanded", "true");
                filter.value = "";
                filter.oninput();
                filter.focus();
                document.addEventListener("pointerdown", outside, true);
            };
            panel.onkeydown = e => {
                if (e.key === "Escape") { e.preventDefault(); e.stopPropagation(); close(true); }
                else if (e.key === "Enter" && e.target === filter) {
                    e.preventDefault();
                    items.find(item => !item.hidden)?.click();
                } else if (e.key === "ArrowDown" || e.key === "ArrowUp") {
                    e.preventDefault();
                    const focusable = [filter, ...items.filter(item => !item.hidden)];
                    const at = focusable.indexOf(document.activeElement);
                    focusable[(at + (e.key === "ArrowDown" ? 1 : -1) + focusable.length) % focusable.length].focus();
                }
            };
        }
        for (const page of pages) {
            for (const url of page.links) {
                const target = byUrl.get(url);
                if (!target) continue;
                target.neighbors.add(page);
                page.neighbors.add(target);
            }
        }
        let current = pages.find(p => p.href.pathname === location.pathname ||
            p.href.pathname === location.pathname + "index.html") || pages[0];
        let nearby = host.dataset.scope === "local";
        // Local shows the pages up to `reach` link steps away. A tag narrows any view
        // to its pages, while the selected page always stays visible as the pivot.
        const scopeSelect = host.querySelector(".graph-scope");
        const syncScope = scopeMenu(scopeSelect);
        const tagSelect = picker(host.querySelector(".graph-tag"));
        let reach = 1, tagFilter = "";
        const tagCounts = new Map();
        for (const page of pages)
            for (const tag of page.tags ?? []) tagCounts.set(tag, (tagCounts.get(tag) || 0) + 1);
        if (tagCounts.size) {
            tagSelect.items = [{value:"", label:"All tags"},
                ...[...tagCounts].sort(([a],[b]) => a.localeCompare(b))
                    .map(([tag, count]) => ({value:tag, label:"#" + tag, hint:count + (count === 1 ? " page" : " pages")}))];
            tagSelect.hidden = false;
        }
        function selectNodes() {
            let chosen = pages;
            if (nearby) {
                const seen = new Set([current]);
                let ring = [current];
                for (let step = 0; step < reach; step++) {
                    const next = [];
                    for (const p of ring) for (const q of p.neighbors)
                        if (!seen.has(q)) { seen.add(q); next.push(q); }
                    ring = next;
                }
                chosen = [...seen];
            }
            if (tagFilter) chosen = chosen.filter(p => p === current || p.tags?.includes(tagFilter));
            return chosen;
        }
        // The galaxy opens in 3D. The flat view stays one click away, or `?graph=2d` in the URL.
        let spatial = new URLSearchParams(location.search).get("graph") !== "2d";
        let yaw = .34, pitch = -.3;
        // 0 is the flat view and 1 the full perspective; values between morph the two.
        let morph = spatial ? 1 : 0, swing = 0;
        let panning = false;
        let lastPick = null, stopSettle = () => {};
        function updateGesture() {
            pan.hidden = !spatial;
            pan.setAttribute("aria-pressed", panning);
            const action = spatial && !panning ? "orbit" : "pan";
            const shortcut = spatial ? panning ? "Turn off Pan to orbit." : "Shift, the middle button or Pan moves the view." : "";
            // A short hint rests on the graph until the first interaction; the full
            // instructions stay in the canvas label for assistive technology.
            host.querySelector(".graph-hint").textContent =
                `Drag to ${action} · right-click a page for its links · double-click to open`;
            svg.setAttribute("aria-label", `Page connections. Arrow keys ${action}. ${shortcut} Plus and minus zoom. Drag a page to move it, double-click to open it. Shift+F10 opens the menu of the selected page with its links.`);
        }
        pan.onclick = () => { panning = !panning; updateGesture(); };
        for (const type of ["pointerdown", "wheel", "keydown"])
            svg.addEventListener(type, () => host.classList.add("graph-used"), {once:true});
        let zoom, x, y, drag;
        // A modal keeps the graph usable in browsers without the Fullscreen API.
        const spacer = document.createElement("div");
        const dialog = document.createElement("dialog");
        dialog.className = "graph-dialog";
        dialog.setAttribute("aria-label", "Fullscreen page graph");
        host.after(dialog);
        function updateExpand() {
            const label = dialog.open ? "Exit fullscreen" : "Enter fullscreen";
            expand.title = label;
            expand.setAttribute("aria-label", label);
            expand.querySelector("path").setAttribute("d", dialog.open
                ? "M3 8h5V3m4 0v5h5m0 4h-5v5m-4 0v-5H3"
                : "M3 8V3h5m4 0h5v5m0 4v5h-5m-4 0H3v-5");
            expand.focus({preventScroll:true});
        }
        expand.onclick = () => {
            if (dialog.open) return dialog.close();
            spacer.style.height = host.offsetHeight + "px";
            host.before(spacer);
            dialog.append(host);
            dialog.showModal();
            // Fill the whole screen where the browser allows it; the modal alone
            // still fills the window where it does not.
            dialog.requestFullscreen?.().catch(() => {});
            updateExpand();
        };
        // Escape always ends the browser's fullscreen first, also when it only meant to
        // close a menu. The modal then stays open and still fills the window.
        dialog.onclose = () => {
            if (document.fullscreenElement === dialog) document.exitFullscreen().catch(() => {});
            spacer.replaceWith(host);
            updateExpand();
        };
        let resize;
        const layer = element("g", svg);
        // A soft dot marks the orbit's pivot while the 3D view turns or pans.
        const pivot = element("circle", svg, {class:"graph-pivot", r:2.5, "aria-hidden":true});
        // A click focuses the canvas, and a key pressed afterwards (Shift to pan)
        // would make browsers draw the keyboard ring. Keep it for keyboard focus only.
        svg.addEventListener("blur", () => svg.removeAttribute("data-pointer-focus"));
        const defs = element("defs", svg);
        function glow(index, kind) {
            const id = `graph-${instance}-${kind}-${index%8}`;
            if (!defs.querySelector("#"+id)) {
                const gradient = element("radialGradient", defs, {id, class:"group-"+index%8});
                const stops = kind === "cloud" ? [1,.65,.16,0] : [1,.45,.08,0];
                stops.forEach((value,i) => element("stop", gradient, {offset:[0,.28,.7,1][i], "stop-opacity":value}));
            }
            return `url(#${id})`;
        }
        select.items = [...pages].sort((a,b) => a.title.localeCompare(b.title))
            .map(page => ({value:page.url, label:page.title, hint:decodeURIComponent(page.url)}));

        function element(name, parent, attrs = {}) {
            const item = document.createElementNS(svg.namespaceURI, name);
            for (const [key, value] of Object.entries(attrs)) item.setAttribute(key, value);
            parent.append(item);
            return item;
        }

        const origin = current;
        const history = [];
        const layouts = new Map();
        const reduced = matchMedia("(prefers-reduced-motion: reduce)");
        let snapshot, finish = () => {};

        // The menu of a page, opened by right-click, long press or Shift+F10: open
        // the page, explore from it, or follow one of its links. It replaces a
        // permanent bar under the graph, so the graph itself stays uncluttered.
        const menu = document.createElement("div");
        menu.className = "graph-menu";
        menu.setAttribute("role", "dialog");
        menu.hidden = true;
        svg.parentNode.append(menu);
        let shown = 0, menuPage = null, longPressed = false, resting = false;
        // A click into empty space lets the overview rest: no page stands out until
        // the reader picks one again. The picker keeps the page for Neighbors.
        function rest(on) {
            resting = on;
            host.classList.toggle("resting", on);
        }
        function outsideMenu(e) { if (!menu.contains(e.target)) closeMenu(false); }
        function closeMenu(refocus) {
            if (menu.hidden) return;
            menu.hidden = true;
            document.removeEventListener("pointerdown", outsideMenu, true);
            if (refocus) svg.focus({preventScroll:true});
        }
        function menuItem(tag, text, hint) {
            const item = document.createElement(tag);
            item.className = "graph-menu-item";
            if (tag === "button") item.type = "button";
            item.append(text);
            if (hint) {
                const small = document.createElement("small");
                small.textContent = hint;
                item.append(small);
            }
            return item;
        }
        function openMenu(page, clientX, clientY) {
            finish();
            menuPage = page;
            menu.setAttribute("aria-label", page.title);
            const head = document.createElement("div");
            head.className = "graph-menu-head";
            const title = document.createElement("strong");
            title.textContent = page.title;
            const count = document.createElement("small");
            count.textContent = page.neighbors.size + " connected";
            head.append(title, count);
            const items = [];
            const open = menuItem("a", "Open page ↗");
            open.href = page.href;
            items.push(open);
            if (page !== current) {
                const explore = menuItem("button", "Explore from here");
                explore.onclick = () => { closeMenu(true); visit(page); };
                items.push(explore);
            }
            menu.replaceChildren(head, ...items);
            if (page.neighbors.size) {
                const label = document.createElement("div");
                label.className = "graph-menu-label";
                label.textContent = "Connected pages";
                const list = document.createElement("div");
                list.className = "graph-menu-list";
                const links = [...page.neighbors].sort((a,b) => a.title.localeCompare(b.title)).map(neighbor => {
                    const item = menuItem("button", neighbor.title, decodeURIComponent(neighbor.url));
                    item.onclick = () => { closeMenu(true); visit(neighbor); };
                    return item;
                });
                list.append(...links);
                menu.append(label);
                if (links.length > 8) {
                    const filter = document.createElement("input");
                    filter.type = "search";
                    filter.className = "graph-menu-filter";
                    filter.placeholder = "Filter connected pages";
                    filter.setAttribute("aria-label", "Filter connected pages");
                    filter.oninput = () => {
                        const query = filter.value.trim().toLowerCase();
                        for (const item of links) item.hidden = Boolean(query) && !item.textContent.toLowerCase().includes(query);
                    };
                    menu.append(filter);
                }
                menu.append(list);
            }
            const stage = svg.parentNode.getBoundingClientRect();
            menu.hidden = false;
            menu.style.left = Math.max(8, Math.min(clientX-stage.left+10, stage.width-menu.offsetWidth-8)) + "px";
            menu.style.top = Math.max(8, Math.min(clientY-stage.top+10, stage.height-menu.offsetHeight-8)) + "px";
            document.addEventListener("pointerdown", outsideMenu, true);
            items[0].focus({preventScroll:true});
        }
        menu.onkeydown = e => {
            if (e.key === "Escape") {
                e.preventDefault();
                e.stopPropagation();
                return closeMenu(true);
            }
            if (e.key === "Tab") return closeMenu(false);
            if (e.key !== "ArrowDown" && e.key !== "ArrowUp") return;
            e.preventDefault();
            const focusable = [...menu.querySelectorAll("a, button, input")].filter(item => !item.hidden);
            const index = focusable.indexOf(document.activeElement);
            focusable[(index + (e.key === "ArrowDown" ? 1 : -1) + focusable.length) % focusable.length]?.focus();
        };
        function visit(page) {
            finish();
            if (page === current) return;
            history.push(snapshot());
            // Inside a highlighted group of the overview the reader stays in that context:
            // the group stays and the view holds still, only the selection moves.
            if (!nearby && highlighted !== null && page.sectionIndex === highlighted) {
                const view = snapshot();
                // World positions are kept relative to the selected page; move the
                // pivot along so it stays on the same spot of the galaxy.
                // Use the layout positions: a page dragged aside returns to its spot on render.
                if (page.home && current.home) view.focus = view.focus.map((f, i) => f - (page.home[i] - current.home[i]));
                // The projection leans toward the selected page; keep the group's middle where it was.
                const members = pages.filter(p => p.sectionIndex === highlighted && p.group?.isConnected);
                const middle = () => members.reduce((m, p) => [m[0] + p.x/members.length, m[1] + p.y/members.length], [0, 0]);
                const [mx, my] = middle(), sx = x + mx*zoom, sy = y + my*zoom;
                current = page;
                render(view);
                const [nx, ny] = middle();
                x += sx - (x + nx*zoom);
                y += sy - (y + ny*zoom);
                return resize();
            }
            const start = new Map();
            for (const p of pages) {
                if (p.group?.parentNode === layer)
                    start.set(p, {x:x+p.x*zoom, y:y+p.y*zoom});
            }
            current = page;
            highlighted = null;
            render(null, start);
        }
        back.onclick = () => {
            finish();
            const previous = history.pop();
            if (!previous) return;
            ({current, nearby, spatial, panning, highlighted, yaw, pitch, reach, tagFilter} = previous);
            render(previous);
            if (back.hidden) select.focus({preventScroll:true});
        };
        reduced.addEventListener("change", () => { if (reduced.matches) finish(); });
        function render(previous = null, start = null, from = null) {
            closeMenu(false);
            finish();
            stopSettle();
            morph = spatial ? 1 : 0;
            swing = 0;
            rest(false);
            back.hidden = history.length === 0;
            // Back names the view it returns to: the page, scope or tag chosen before.
            const before = history.at(-1);
            const target = !before ? "" : before.current !== current ? before.current.title
                : before.nearby !== nearby || before.reach !== reach
                    ? scopeSelect.querySelector(`option[value="${before.nearby ? before.reach : "site"}"]`).textContent
                : before.tagFilter !== tagFilter ? (before.tagFilter ? "#" + before.tagFilter : "All tags") : "previous view";
            back.querySelector("span").textContent = target;
            back.title = "Back to " + target;
            back.setAttribute("aria-label", back.title);
            host.classList.toggle("exploring", history.length > 0);
            // Back takes the hint's place, so the hint leaves for good once there is a way back.
            if (history.length) host.classList.add("graph-used");
            select.value = current.url;
            // The button names the view it switches to, as map apps do.
            depth.textContent = spatial ? "2D" : "3D";
            depth.title = spatial ? "Lay the graph flat" : "Tilt the graph up into 3D";
            depth.setAttribute("aria-label", spatial ? "Switch to 2D" : "Switch to 3D");
            host.classList.toggle("spatial", spatial);
            updateGesture();
            // The point the 3D view orbits, in world space. Panning moves it, so the
            // view always turns around what sits in the middle of the screen.
            let focus = [0, 0, 0];
            scopeSelect.value = nearby ? String(reach) : "site";
            syncScope();
            tagSelect.value = tagFilter;
            const nodes = selectNodes();
            showGroups(nodes, chooseGroup);
            const visible = new Set(nodes);
            // Direct neighbors a tag filter hides take no part in labels or framing.
            const linked = new Set([...current.neighbors].filter(p => visible.has(p)));
            const edges = [];
            nodes.forEach((p, i) => {
                p.index = i;
                p.incident = [];
                const angle = 2 * Math.PI * p.sectionIndex / sections.length;
                const radius = nearby || sections.length === 1 ? 0 : (spatial ? 85 : 110) * Math.sqrt(nodes.length);
                p.anchorX = Math.cos(angle) * radius;
                p.anchorY = Math.sin(angle) * radius;
                p.anchorZ = spatial ? radius * Math.cos(2 * angle) * .72 : 0;
                p.z = spatial ? p.anchorZ + Math.sin(i * 1.75) * 170 : 0;
                p.x = Math.cos(i * 2.4) * Math.sqrt(i) * 55;
                p.y = Math.sin(i * 2.4) * Math.sqrt(i) * 55;
            });
            for (const p of nodes) {
                for (const q of p.neighbors) {
                    if (visible.has(q) && p.index < q.index) edges.push([p, q]);
                }
            }
            // In the spatial overview the pivot section occupies the middle. Spread
            // the others around it, placing the larger clusters on opposite sides.
            const clusters = new Map();
            for (const p of nodes) {
                if (!clusters.has(p.sectionIndex)) clusters.set(p.sectionIndex, []);
                clusters.get(p.sectionIndex).push(p);
            }
            // Sections become clouds in the overview and also in a larger neighborhood. The
            // middle belongs to the section of the page the view grows from: the first page
            // in the overview, the selected one in a neighborhood.
            const hub = nearby ? current : origin;
            const grouped = clusters.size > 1 && (!nearby || nodes.length >= 12);
            const outer = [...clusters.values()].filter(group => !group.includes(hub))
                .sort((a,b) => b.length-a.length);
            if (grouped) {
                const spacing = 119 * (Math.sqrt(clusters.get(hub.sectionIndex)?.length ?? 0) +
                    Math.sqrt(outer[0].length) + 2);
                for (const members of clusters.values()) {
                    const rank = outer.indexOf(members);
                    const slot = Math.floor(rank/2) + (rank%2 ? Math.ceil(outer.length/2) : 0);
                    const angle = 2*Math.PI*slot/outer.length - .3;
                    const radius = rank < 0 ? 0 : spacing;
                    members.sort((a,b) => Number(b === hub)-Number(a === hub) ||
                        Number(hub.neighbors.has(a))-Number(hub.neighbors.has(b)) ||
                        b.neighbors.size-a.neighbors.size);
                    members.forEach((p,i) => {
                        const r = (members.length < 6 ? 150 : 112)*Math.sqrt(i);
                        p.anchorX = 1.48*radius*Math.cos(angle) + r*Math.cos(2.4*i);
                        p.anchorY = radius*Math.sin(angle) + r*Math.sin(2.4*i);
                        p.anchorZ = radius*Math.sin(2*angle)*.46 + 110*Math.sin(i*1.7);
                        p.x = p.anchorX;
                        p.y = p.anchorY;
                        p.z = p.anchorZ;
                    });
                }
            }
            // The layout depends only on which pages show and how, not on the selected
            // page, so moving between pages reuses it instead of simulating again.
            const layoutKey = [spatial, nearby, hub.url, ...nodes.map(p => p.url)].join("\n");
            const cached = layouts.get(layoutKey);
            if (cached) nodes.forEach((p, i) => [p.x, p.y, p.z] = cached[i]);
            const gravity = grouped ? .09 : .028;
            for (let step = 0; step < (cached ? 0 : 90); step++) {
                for (const p of nodes) {
                    p.dx = (p.anchorX - p.x) * gravity;
                    p.dy = (p.anchorY - p.y) * gravity;
                    p.dz = (p.anchorZ - p.z) * gravity;
                }
                // Sample a rotating subset of pairs on large sites.
                const stride = Math.ceil(nodes.length / 300);
                for (const p of nodes) {
                    for (let j = p.index + 1 + step % stride; j < nodes.length; j += stride) {
                        const q = nodes[j];
                        pull(p, q, -750 * stride / (1 + (p.x-q.x)**2 + (p.y-q.y)**2 + (p.z-q.z)**2));
                    }
                }
                for (const [p,q] of edges) {
                    const internal = p.section === q.section || (nearby && !grouped);
                    pull(p, q, grouped ? (internal ? .008 : .00025) : (internal ? .085 : .012));
                }
                for (const p of nodes) {
                    const speed = Math.min(1, (90-step) / (1 + Math.hypot(p.dx,p.dy,p.dz)));
                    p.x += p.dx * speed;
                    p.y += p.dy * speed;
                    p.z += p.dz * speed;
                }
            }
            if (!cached) {
                layouts.set(layoutKey, nodes.map(p => [p.x, p.y, p.z]));
                if (layouts.size > 8) layouts.delete(layouts.keys().next().value);
            }
            layer.replaceChildren();
            const regions = [];
            if (grouped) {
                for (const [index, members] of clusters) {
                    const region = element("g", layer, {class:"graph-region group-" + index%8,
                        "aria-hidden":true});
                    const boundary = element("ellipse", region, {fill:glow(index, "cloud")});
                    const caption = element("text", region, {"text-anchor":"middle"});
                    caption.textContent = sections[index] ?? "Site root";
                    regions.push({members, boundary, caption, half:caption.getComputedTextLength()/2+5});
                }
            }
            edges.sort(([a,b],[c,d]) => Number(a === current || b === current)-Number(c === current || d === current));
            const lines = [];
            const centers = new Map();
            for (const [p,q] of edges) {
                if (grouped && p.section !== q.section && p !== current && q !== current) {
                    lines.push(element("path", layer, {class:"graph-curve"}));
                    continue;
                }
                lines.push(element("line", layer, {x1:p.x, y1:p.y, x2:q.x, y2:q.y,
                    class: p === current || q === current ? "connected" : p.section !== q.section ? "bridge" : "within group-" + p.sectionIndex%8}));
            }
            for (const p of nodes) {
                const group = element("g", layer, {transform:`translate(${p.x} ${p.y})`,
                    class:p === current ? "selected" : current.neighbors.has(p) ? "connected" : ""});
                p.group = group;
                group.classList.add("group-" + p.sectionIndex%8);
                group.style.setProperty("--order", Math.min(150, Math.round(Math.hypot(p.x-current.x, p.y-current.y)/12)));
                element("title", group).textContent = p.title + " · " + decodeURIComponent(p.url);
                p.hit = element("circle", group, {r:15, fill:"transparent"});
                if (p === current) p.ring = element("circle", group, {r:12, class:"graph-ring"});
                p.halo = element("circle", group, {class:"graph-halo", fill:glow(p.sectionIndex, "star")});
                p.dot = marker(group, p.sectionIndex);
                p.core = element("circle", group, {class:"graph-core"});
                p.label = element("text", group, {y:26, "text-anchor":"middle"});
                p.label.textContent = p.title;
                // Hovering lights up a page's links and names the pages at their ends.
                group.onpointerenter = () => {
                    if (drag?.id != null) return;
                    for (const line of p.incident) line.classList.add("traced");
                    for (const q of p.neighbors) if (visible.has(q)) q.group.classList.add("traced");
                };
                group.onpointerleave = () => {
                    for (const line of p.incident) line.classList.remove("traced");
                    for (const q of p.neighbors) q.group?.classList.remove("traced");
                };
                group.oncontextmenu = e => {
                    e.preventDefault();
                    // Some touch browsers report a long press themselves; open the menu once.
                    if (drag?.press) {
                        clearTimeout(drag.press);
                        drag = null;
                        longPressed = true;
                    }
                    if (!menu.hidden && menuPage === p) return;
                    openMenu(p, e.clientX, e.clientY);
                };
                group.onclick = () => {
                    // The click that ends a long press belongs to the menu it opened.
                    if (drag?.moved || longPressed) return;
                    if (resting) {
                        rest(false);
                        if (p === current) return;
                    }
                    // The second click of a double-click opens the first page, even if
                    // another one has glided under the pointer in between.
                    if (lastPick && performance.now()-lastPick.time < 650) return;
                    lastPick = {page:p, time:performance.now()};
                    visit(p);
                };
            }
            // Measure every name only after all are in place: one layout pass instead of one per page.
            for (const p of nodes) p.halfWidth = p.label.getComputedTextLength()/2 + 5;
            edges.forEach(([a,b], i) => {
                a.incident.push(lines[i]);
                b.incident.push(lines[i]);
            });
            for (const neighbor of linked) layer.append(neighbor.group);
            layer.append(current.label.parentNode);
            function highlight() {
                const active = highlighted !== null;
                host.classList.toggle("highlighting", active);
                for (const chip of legend.querySelectorAll(":scope > [data-index]"))
                    chip.setAttribute("aria-pressed", Number(chip.dataset.index) === highlighted);
                for (const p of nodes) {
                    const outside = active && p.sectionIndex !== highlighted;
                    p.group.classList.toggle("muted", outside);
                    p.group.classList.toggle("endpoint", outside &&
                        [...p.neighbors].some(q => visible.has(q) && q.sectionIndex === highlighted));
                }
                for (const region of regions)
                {
                    const chosen = region.members[0].sectionIndex === highlighted;
                    region.caption.parentNode.classList.toggle("muted", active && !chosen);
                    region.caption.parentNode.classList.toggle("chosen", active && chosen);
                }
                edges.forEach(([a,b],i) => {
                    const relevant = a.sectionIndex === highlighted || b.sectionIndex === highlighted;
                    lines[i].classList.toggle("muted", active && !relevant);
                    lines[i].classList.toggle("emphasized", active && relevant);
                });
            }
            highlight();
            // Choosing a group glides the camera until the group fills the middle of the
            // view. Clearing it glides back to where the reader was before.
            let framedFrom = null;
            function chooseGroup(index) {
                finish();
                highlighted = highlighted === index ? null : index;
                highlight();
                if (highlighted === null) {
                    if (framedFrom) moveCamera(framedFrom);
                    framedFrom = null;
                    return;
                }
                framedFrom ??= {focus:[...focus], zoom, x, y};
                const members = nodes.filter(p => p.sectionIndex === index);
                const measure = () => {
                    let x1 = Infinity, y1 = Infinity, x2 = -Infinity, y2 = -Infinity;
                    for (const p of members) {
                        x1 = Math.min(x1, p.x); x2 = Math.max(x2, p.x);
                        y1 = Math.min(y1, p.y); y2 = Math.max(y2, p.y);
                    }
                    return {cx:(x1+x2)/2, cy:(y1+y2)/2, w:x2-x1, h:y2-y1};
                };
                const start = [...focus];
                const box = measure();
                const target = {x:width/2, y:height/2, zoom: Math.max(fitted*.8, Math.min(fitted*3,
                    (width*.55)/Math.max(box.w, 1), (height*.55)/Math.max(box.h, 1)))};
                // Orbit the group's center. Section spacing bends the projection a
                // little, so refine the focus against the projected result.
                focus = [0, 1, 2].map(i => members.reduce((sum, p) => sum + p.world[i], 0)/members.length);
                for (let pass = 0; pass < 6; pass++) {
                    project();
                    const now = measure();
                    if (Math.hypot(now.cx, now.cy)*target.zoom < 2) break;
                    panBy(-now.cx*target.zoom, -now.cy*target.zoom, target.zoom);
                }
                target.focus = focus;
                focus = start;
                project();
                moveCamera(target);
            }
            function moveCamera(to) {
                const from = {focus:[...focus], zoom, x, y};
                let frame;
                finish = () => {
                    cancelAnimationFrame(frame);
                    finish = () => {};
                    ({zoom, x, y} = to);
                    focus = [...to.focus];
                    project();
                    draw();
                };
                if (reduced.matches) return finish();
                const since = performance.now();
                function tick(now) {
                    const t = Math.min(1, Math.max(0, now-since)/620);
                    if (t >= 1) return finish();
                    const ease = 1-(1-t)**3;
                    focus = from.focus.map((value, i) => value + (to.focus[i]-value)*ease);
                    zoom = from.zoom*(to.zoom/from.zoom)**ease;
                    x = from.x + (to.x-from.x)*ease;
                    y = from.y + (to.y-from.y)*ease;
                    project();
                    draw();
                    frame = requestAnimationFrame(tick);
                }
                frame = requestAnimationFrame(tick);
            }
            // Keep the simulated positions in world space. Project around the selected
            // page with a camera beyond the bounding sphere, even at a half turn.
            let distance = 1;
            for (const p of nodes) {
                p.world = [p.x-current.x, p.y-current.y, p.z-current.z];
                // The layout position, untouched by dragging, for a move between pages.
                p.home = [p.x, p.y, p.z];
                distance = Math.max(distance, 1.8 * Math.hypot(...p.world));
                p.depthScale = 1;
            }
            // The camera's screen axes in world space, blended by the morph between flat and 3D.
            function axes() {
                const angle = yaw*morph + swing;
                const c = Math.cos(angle), s = Math.sin(angle);
                const up = Math.cos(pitch*morph), tilt = Math.sin(pitch*morph);
                return {c, s, up, tilt};
            }
            // Move the focus so the view shifts by (dx, dy) screen pixels.
            function panBy(dx, dy, scale = zoom) {
                const {c, s, up, tilt} = axes();
                focus[0] -= (c*dx + tilt*s*dy)/scale;
                focus[1] -= up*dy/scale;
                focus[2] -= (s*dx - tilt*c*dy)/scale;
            }
            function project() {
                const {c, s, up, tilt} = axes();
                for (const p of nodes) {
                    const u = p.world[0]-focus[0], v = p.world[1]-focus[1], w = p.world[2]-focus[2];
                    const horizontal = c*u + s*w;
                    const back = c*w - s*u;
                    const depth = up*back + tilt*v;
                    p.depthScale = 1 + (distance/(distance-depth) - 1)*morph;
                    p.x = p.plainX = horizontal*p.depthScale;
                    p.y = p.plainY = (up*v-tilt*back)*p.depthScale;

                    p.dot.style.opacity = p === current || current.neighbors.has(p)
                        ? 1 : Math.min(1, .5+.48*p.depthScale);
                }
                // Keep symbols from covering one another when viewed nearly edge-on.
                // Only adjust the projection, leaving the orbit and its pivot intact.
                if (grouped) {
                    for (const members of clusters.values()) {
                        let sx = 0, sy = 0;
                        for (const p of members) { sx += p.x; sy += p.y; }
                        centers.set(members[0].sectionIndex, {x:sx/members.length, y:sy/members.length});
                        if (members.length > 200) continue;
                        // While the view turns, one pass per frame keeps it fluid; at rest four.
                        const passes = host.classList.contains("steering") ? 1 : 4;
                        for (let pass = 0; pass < passes; pass++) {
                            for (let i = 0; i < members.length; ++i) {
                                const a = members[i];
                                for (let j = i+1; j < members.length; ++j) {
                                    const b = members[j];
                                    const dx = a.x-b.x, dy = a.y-b.y;
                                    const minimum = a === hub ? 168 : 115;
                                    if (dx*dx + dy*dy >= minimum*minimum) continue;
                                    const d = Math.hypot(dx, dy) || 1;
                                    const shift = (minimum-d)/d * (a === hub ? 1 : .5);
                                    if (a !== hub) { a.x += shift*dx; a.y += shift*dy; }
                                    b.x -= shift*dx;
                                    b.y -= shift*dy;
                                }
                            }
                        }
                    }
                    // Ease apart projected clusters at oblique angles. Keep the
                    // selected section anchored, and cap displacement near crossings.
                    if (clusters.size <= 32) {
                        for (const [section, members] of clusters) {
                            const center = centers.get(section);
                            center.radius = 0;
                            for (const p of members)
                                center.radius = Math.max(center.radius, Math.hypot(p.x-center.x, p.y-center.y));
                        }
                        for (const [section, members] of clusters) {
                            if (section === hub.sectionIndex) continue;
                            const a = centers.get(section);
                            let sx = 0, sy = 0;
                            for (const [key, b] of centers) {
                                if (section === key) continue;
                                const dx = a.x-b.x, dy = a.y-b.y, d = Math.hypot(dx,dy);
                                const gap = a.radius+b.radius+250-d;
                                if (gap <= 0) continue;
                                const weight = key === hub.sectionIndex ? 1 : .5;
                                const shift = weight*Math.min(420,gap)/Math.max(d,450);
                                sx += shift*dx;
                                sy += shift*dy;
                            }
                            for (const p of members) { p.x += sx; p.y += sy; }
                            a.shift = {sx,sy};
                        }
                        for (const center of centers.values()) {
                            if (!center.shift) continue;
                            center.x += center.shift.sx;
                            center.y += center.shift.sy;
                        }
                    }
                }
                // Screen-space separation must never pull the pivot away from the middle.
                // Undo the displacement of the pages nearest to it, weighted steeply by
                // distance so the correction stays smooth while the pivot moves.
                let shiftX = 0, shiftY = 0, total = 0;
                for (const p of nodes) {
                    const weight = 1/(p.plainX**2 + p.plainY**2 + 400)**2;
                    shiftX += (p.plainX-p.x)*weight;
                    shiftY += (p.plainY-p.y)*weight;
                    total += weight;
                }
                shiftX /= total;
                shiftY /= total;
                for (const p of nodes) { p.x += shiftX; p.y += shiftY; }
                for (const center of centers.values()) { center.x += shiftX; center.y += shiftY; }
                for (const p of nodes) p.group.setAttribute("transform", `translate(${p.x} ${p.y})`);
                updateEdges();
            }
            function updateEdges(light = 1) {
                edges.forEach(([a,b], i) => {
                    const line = lines[i];
                    if (line.classList.contains("graph-curve")) {
                        // Route links between the same sections through a common bend.
                        // Bend around the pivot when neither end belongs to its section.
                        const from = centers.get(a.sectionIndex), to = centers.get(b.sectionIndex);
                        const lift = a.section === current.section || b.section === current.section ? .5 : .7;
                        const mx = (from.x+to.x)*lift, my = (from.y+to.y)*lift;
                        const dx = (to.x-from.x)*.18, dy = (to.y-from.y)*.18;
                        line.setAttribute("d", `M${a.x} ${a.y} Q${mx-dx} ${my-dy} ${mx} ${my} T${b.x} ${b.y}`);
                        return;
                    }
                    const source = b === current ? b : a, target = b === current ? a : b;
                    const progress = source === current ? light : 1;
                    line.setAttribute("x1", source.x);
                    line.setAttribute("y1", source.y);
                    line.setAttribute("x2", source.x+(target.x-source.x)*progress);
                    line.setAttribute("y2", source.y+(target.y-source.y)*progress);
                });
            }
            project();
            // Announced to assistive technology; the page menu shows the same.
            shown = nodes.length;
            detail.textContent = `${current.title} · ${current.neighbors.size} connected · ${shown} shown`;
            // The number of pages on screen rests in a corner of the graph.
            const number = document.createElement("strong");
            number.textContent = shown;
            host.querySelector(".graph-count").replaceChildren(number,
                shown === pages.length ? (shown === 1 ? " page" : " pages") : ` of ${pages.length} pages`);
            let width, height, fitted;
            const fitScale = () => Math.min(1.6, (width-(grouped && width > 500 ? 88 : 48))/bounds.width,
                (height-(grouped && width > 500 ? 106 : 60))/bounds.height);
            let bounds;
            resize = () => {
                finish();
                if (svg.clientWidth <= 48 || svg.clientHeight <= 60) return;
                if (!fitted) return fit.onclick();
                if (width === svg.clientWidth && height === svg.clientHeight) return draw();
                const cx = (width/2-x)/zoom, cy = (height/2-y)/zoom;
                width = svg.clientWidth;
                height = svg.clientHeight;
                zoom *= fitScale()/fitted;
                fitted = fitScale();
                x = width/2-cx*zoom;
                y = height/2-cy*zoom;
                draw();
            };
            fit.onclick = () => {
                finish();
                if (spatial) { focus = [0, 0, 0]; project(); }
                for (const p of nodes) {
                    p.label.removeAttribute("transform");
                    p.halo.removeAttribute("r");
                    p.core.removeAttribute("r");
                    p.hit.setAttribute("r", 15);
                    p.dot.removeAttribute("transform");
                    if (p === current) p.ring.removeAttribute("transform");
                }
                width = svg.clientWidth;
                height = svg.clientHeight;
                if (width <= 48 || height <= 60) return;
                for (const {boundary, caption} of regions) { boundary.removeAttribute("rx"); boundary.removeAttribute("ry"); caption.removeAttribute("transform"); }
                bounds = layer.getBBox();
                if (spatial) {
                    const rx = Math.max(12, -bounds.x, bounds.x + bounds.width);
                    const ry = Math.max(12, -bounds.y, bounds.y + bounds.height);
                    bounds = {x:-rx, y:-ry, width:2*rx, height:2*ry};
                }
                zoom = fitted = fitScale();
                x = (svg.clientWidth-bounds.width*zoom)/2 - bounds.x*zoom;
                y = (svg.clientHeight-bounds.height*zoom)/2 - bounds.y*zoom;
                draw();
            };
            fit.onclick();
            snapshot = () => ({current, nearby, spatial, panning, highlighted, yaw, pitch, reach, tagFilter, focus:[...focus],
                zoom, x, y, width, height, fitted, bounds});
            if (previous) {
                ({zoom, x, y, width, height, fitted, bounds} = previous);
                focus = [...previous.focus];
                project();
                resize();
            } else if (start && fitted) {
                // Frame the new pivot and its neighbors. The overview keeps the same
                // section layout across visits, so the surrounding pages stay familiar.
                if (!nearby) {
                    let rx = 1, ry = 1;
                    for (const p of linked) {
                        rx = Math.max(rx, Math.abs(p.x));
                        ry = Math.max(ry, Math.abs(p.y));
                    }
                    const framing = Math.min((width-90)/(2*rx), (height-90)/(2*ry));
                    // From the overview the view moves in on the page and its neighbors.
                    // A reader who has zoomed in already keeps that zoom; the view only glides.
                    const before = history.at(-1).zoom;
                    zoom = before > fitted*1.05 ? before
                        : Math.max(fitted, Math.min(before*1.25, framing, fitted*2.6));
                    x = width/2;
                    y = height/2;
                }
                draw();
                if (!reduced.matches) glide(start);
            } else if (from?.zoom && fitted && !reduced.matches) {
                morphFrom(from);
            }

            // Tilt between the flat and the spatial view instead of jumping. Entering 3D
            // turns the galaxy a little on the way, so its depth shows at once.
            function morphFrom(from) {
                const to = {zoom, x, y}, target = morph, entering = spatial;
                let frame;
                const since = performance.now();
                finish = () => {
                    cancelAnimationFrame(frame);
                    finish = () => {};
                    morph = target;
                    swing = 0;
                    ({zoom, x, y} = to);
                    project();
                    draw();
                };
                function tick(now) {
                    const t = Math.min(1, Math.max(0, now-since)/820);
                    if (t >= 1) return finish();
                    const ease = t < .5 ? 4*t*t*t : 1-(-2*t+2)**3/2;
                    morph = from.morph + (target-from.morph)*ease;
                    swing = entering ? .55*Math.sin(Math.PI*ease) : 0;
                    zoom = from.zoom*(to.zoom/from.zoom)**ease;
                    x = from.x + (to.x-from.x)*ease;
                    y = from.y + (to.y-from.y)*ease;
                    project();
                    draw();
                    frame = requestAnimationFrame(tick);
                }
                tick(since);
            }

            function glide(start) {
                const end = nodes.map(p => ({x:p.x, y:p.y}));
                let frame;
                const since = performance.now();
                host.classList.add("gliding");
                function paint(move, light) {
                    nodes.forEach((p,i) => {
                        const from = start.get(p) || start.get(current);
                        if (!from) return;
                        p.x = end[i].x + ((from.x-x)/zoom-end[i].x)*(1-move);
                        p.y = end[i].y + ((from.y-y)/zoom-end[i].y)*(1-move);
                        p.group.setAttribute("transform", `translate(${p.x} ${p.y})`);
                    });
                    updateEdges(light);
                    draw();
                }
                finish = () => {
                    cancelAnimationFrame(frame);
                    host.classList.remove("gliding");
                    finish = () => {};
                    project();
                    draw();
                };
                function tick(now) {
                    const elapsed = Math.max(0, now-since);
                    if (elapsed >= 650) return finish();
                    const t = Math.min(1, elapsed/320);
                    paint(t*t*(3-2*t), Math.max(0, (elapsed-260)/390));
                    frame = requestAnimationFrame(tick);
                }
                tick(since);
            }
            function draw() {
                layer.setAttribute("transform", `translate(${x} ${y}) scale(${zoom})`);
                pivot.setAttribute("cx", x);
                pivot.setAttribute("cy", y);
                // Index occupied space in horizontal strips so labels avoid both markers and other labels.
                const rows = new Map();
                function reserve(left, top, halfWidth, halfHeight, force) {
                    const first = Math.floor((top-halfHeight)/20);
                    const last = Math.floor((top+halfHeight)/20);
                    if (!force) {
                        if (left < halfWidth || left > width-halfWidth || top < 10 || top > height-10) return false;
                        for (let row = first; row <= last; row++) {
                            if (rows.get(row)?.some(b => Math.abs(b.left-left) < halfWidth+b.halfWidth &&
                                Math.abs(b.top-top) < halfHeight+b.halfHeight)) return false;
                        }
                    }
                    for (let row = first; row <= last; row++) {
                        if (!rows.has(row)) rows.set(row, []);
                        rows.get(row).push({left, top, halfWidth, halfHeight});
                    }
                    return true;
                }
                for (const p of nodes) {
                    const compact = grouped ? Math.max(.65, Math.min(1, width/720)) : 1;
                    p.markerScale = p === current ? 1 : Math.min(1.6,p.depthScale)*compact;
                    const radius = p === current ? 12 : 7*p.markerScale;
                    reserve(p.x*zoom+x, p.y*zoom+y, radius, radius, true);
                }
                // Soft section clouds follow their projected bounds without obscuring crossings.
                for (const {members, boundary, caption, half} of regions) {
                    let x1 = Infinity, y1 = Infinity, x2 = -Infinity, y2 = -Infinity;
                    for (const p of members) {
                        x1 = Math.min(x1,p.x);
                        x2 = Math.max(x2,p.x);
                        y1 = Math.min(y1,p.y);
                        y2 = Math.max(y2,p.y);
                    }
                    const left = (x1+x2)/2, top = y1-36/zoom;
                    const margin = Math.min(96,width*.08)/zoom;
                    boundary.setAttribute("cx", left);
                    boundary.setAttribute("cy", (y1+y2)/2);
                    boundary.setAttribute("rx", (x2-x1)*.86 + margin);
                    boundary.setAttribute("ry", (y2-y1)*.86 + margin);
                    const show = width > 460 && reserve(left*zoom+x, top*zoom+y, half, 10, false);
                    caption.setAttribute("transform", `translate(${left} ${top}) scale(${1/zoom})`);
                    caption.style.visibility = show ? "visible" : "hidden";
                }
                // Symbols shrink when zooming out and grow a little when zooming in,
                // so a distant graph reads as a fine pattern instead of clumps.
                const closeness = fitted ? Math.min(1.4, Math.max(.4, (zoom/fitted)**.65)) : 1;
                for (const p of new Set([current, ...linked, ...nodes])) {
                    const left = p.x*zoom+x, top = p.y*zoom+y;
                    const important = p === current || current.neighbors.has(p);
                    const gap = Math.max(19, Math.ceil(12 + 7*p.markerScale));
                    const choices = [[0,gap], [0,-gap]];
                    if (important) {
                        const side = p.halfWidth + 14;
                        choices.push([side,0], [-side,0], [0,34], [0,-34]);
                    }
                    // Name the selected page, its neighbors and the hubs of the site; the
                    // other names appear on hover, so the picture stays calm.
                    const named = p === current || (closeness > .7 && (important || p.neighbors.size >= 6));
                    const offset = named && choices.find(([dx,dy]) => reserve(left+dx, top+dy, p.halfWidth, important ? 10 : 11, false));
                    if (!offset && p === current) reserve(left, top+22, p.halfWidth, 9, true);
                    p.label.setAttribute("x", offset?.[0] ?? 0);
                    p.label.setAttribute("y", (offset?.[1] ?? 22)+4);
                    p.hit.setAttribute("r", 12/zoom);
                    const size = (p === current ? 1.15 : .65 + Math.min(.38, p.neighbors.size * .04)) * closeness;
                    p.halo.setAttribute("r", (p === current ? 34*closeness : 15*size*p.markerScale)/zoom);
                    p.core.setAttribute("r", 2.8*size*p.markerScale/zoom);
                    p.dot.setAttribute("transform", `scale(${size*p.markerScale/zoom})`);
                    if (p === current) p.ring.setAttribute("transform", `scale(${Math.max(.6, closeness)/zoom})`);
                    p.label.setAttribute("transform", `scale(${1/zoom})`);
                    p.label.setAttribute("visibility", offset || p === current ? "visible" : "hidden");
                }
            }
            function scale(factor, cx = svg.clientWidth/2, cy = svg.clientHeight/2) {
                finish();
                if (spatial) { cx = x; cy = y; }
                const next = Math.max(.02, Math.min(6, zoom*factor));
                x = cx + (x-cx)*next/zoom;
                y = cy + (y-cy)*next/zoom;
                zoom = next;
                draw();
            }
            minus.onclick = () => scale(.8);
            plus.onclick = () => scale(1.25);
            svg.onwheel = e => {
                closeMenu(false);
                e.preventDefault();
                const rect = svg.getBoundingClientRect();
                scale(e.deltaY < 0 ? 1.12 : 1/1.12, e.clientX-rect.left, e.clientY-rect.top);
            };
            // Clears a group highlight, and in the overview the emphasis on the selected page.
            const release = () => {
                if (highlighted === null && (nearby || resting)) return false;
                closeMenu(false);
                if (highlighted !== null) chooseGroup(highlighted);
                if (!nearby) rest(true);
                return true;
            };
            // Inside the chosen group's cloud the reader is still looking at that group,
            // so only a click beyond it releases.
            const inChosenCloud = e => {
                const cloud = layer.querySelector(".graph-region.chosen ellipse")?.getBoundingClientRect();
                if (!cloud?.width) return false;
                const dx = (e.clientX - cloud.x - cloud.width/2) / (cloud.width/2);
                const dy = (e.clientY - cloud.y - cloud.height/2) / (cloud.height/2);
                return dx*dx + dy*dy <= 1;
            };
            svg.onclick = e => {
                // A click on a page re-renders the graph before it bubbles up here, so its
                // target is gone from the page by then.
                if (drag?.moved || longPressed || !e.target.isConnected ||
                    nodes.some(p => p.group.contains(e.target))) return;
                if (!inChosenCloud(e)) return release();
                // Within the cloud the group stays; only the selected page lets go.
                closeMenu(false);
                if (!nearby) rest(true);
            };
            svg.onkeydown = e => {
                // Escape releases first; with nothing to release it leaves fullscreen as usual.
                if (e.key === "Escape" && release()) {
                    e.preventDefault();
                    return;
                }
                if (e.key === "ContextMenu" || (e.shiftKey && e.key === "F10")) {
                    e.preventDefault();
                    const box = current.group.getBoundingClientRect();
                    return openMenu(current, box.x+box.width/2, box.y+box.height/2);
                }
                finish();
                const directions = {ArrowLeft:[1,0], ArrowRight:[-1,0], ArrowUp:[0,1], ArrowDown:[0,-1]};
                if (Object.hasOwn(directions, e.key)) {
                    const [dx,dy] = directions[e.key];
                    if (!spatial) {
                        x += dx*35;
                        y += dy*35;
                    } else if (panning || e.shiftKey) {
                        panBy(dx*35, dy*35);
                    } else {
                        yaw -= dx*.12;
                        pitch -= dy*.12;
                    }
                    if (spatial) project();
                    draw();
                } else if (e.key === "+" || e.key === "=") scale(1.25);
                else if (e.key === "-") scale(.8);
                else return;
                e.preventDefault();
            };
            // Dragging a page moves it in the plane of the screen. Its neighbors follow
            // on elastic links, so the structure stretches instead of tearing apart.
            const pulls = new Map();
            let settling = 0;
            stopSettle = () => {
                cancelAnimationFrame(settling);
                settling = 0;
                pulls.clear();
            };
            function moveNode(p, dx, dy) {
                const {c, s, up, tilt} = axes();
                const k = 1/(zoom*p.depthScale);
                const delta = [(c*dx + tilt*s*dy)*k, up*dy*k, (s*dx - tilt*c*dy)*k];
                for (let i = 0; i < 3; i++) p.world[i] += delta[i];
                pulls.delete(p);
                const reached = new Set([p]);
                if (p !== current) reached.add(current);
                const follow = (q, weight) => {
                    if (!visible.has(q) || reached.has(q)) return false;
                    reached.add(q);
                    if (!pulls.has(q)) pulls.set(q, [...q.world]);
                    const target = pulls.get(q);
                    for (let i = 0; i < 3; i++) target[i] += delta[i]*weight;
                    return true;
                };
                const first = [...p.neighbors].filter(q => follow(q, .42));
                for (const q of first) for (const r of q.neighbors) follow(r, .14);
                if (reduced.matches) {
                    for (const [q, target] of pulls) q.world = target;
                    pulls.clear();
                }
                project();
                draw();
                if (!settling && pulls.size) settling = requestAnimationFrame(settle);
            }
            function settle() {
                let moving = false;
                for (const [q, target] of pulls) {
                    for (let i = 0; i < 3; i++) {
                        const d = target[i]-q.world[i];
                        q.world[i] += d*.18;
                        if (Math.abs(d) > .05) moving = true;
                    }
                }
                project();
                draw();
                if (moving) settling = requestAnimationFrame(settle);
                else stopSettle();
            }
            // A quick flick keeps the galaxy turning and lets it slow down by itself.
            function spin(vyaw, vpitch) {
                let frame, last = performance.now();
                host.classList.add("steering");
                finish = () => {
                    cancelAnimationFrame(frame);
                    host.classList.remove("steering");
                    finish = () => {};
                };
                function tick(now) {
                    const dt = Math.min(48, now-last);
                    last = now;
                    yaw += vyaw*dt;
                    pitch += vpitch*dt;
                    const decay = .94**(dt/16);
                    vyaw *= decay;
                    vpitch *= decay;
                    project();
                    draw();
                    if (Math.hypot(vyaw, vpitch) < .00004) return finish();
                    frame = requestAnimationFrame(tick);
                }
                frame = requestAnimationFrame(tick);
            }
            svg.onpointerdown = e => {
                svg.setAttribute("data-pointer-focus", "");
                longPressed = false;
                // The right button belongs to the page menu.
                if (e.button === 2) return;
                finish();
                for (const line of lines) line.classList.remove("traced");
                for (const p of nodes) p.group.classList.remove("traced");
                // The middle button always moves the view, as in 3D tools, and
                // must not start the browser's own autoscroll.
                const middle = e.button === 1;
                if (middle) e.preventDefault();
                e.target.setPointerCapture(e.pointerId);
                // Every page can be dragged, the selected one too.
                const node = !middle && nodes.find(p => p.group.contains(e.target));
                drag = {id:e.pointerId, yaw, pitch, pan:panning || e.shiftKey || middle,
                    x:e.clientX-x, y:e.clientY-y, node, lastX:e.clientX, lastY:e.clientY,
                    time:performance.now(), vyaw:0, vpitch:0};
                // A long press on a page opens its menu on touch screens.
                const pressed = e.pointerType === "touch" && nodes.find(p => p.group.contains(e.target));
                if (pressed) drag.press = setTimeout(() => {
                    longPressed = true;
                    drag = null;
                    if (menu.hidden || menuPage !== pressed) openMenu(pressed, e.clientX, e.clientY);
                }, 550);
            };
            svg.onpointermove = e => {
                if (drag?.id !== e.pointerId) return;
                if (Math.hypot(e.clientX-drag.x-x,e.clientY-drag.y-y)>3) drag.moved = true;
                if (!drag.moved) return;
                host.classList.add("dragging");
                const stepX = e.clientX-drag.lastX, stepY = e.clientY-drag.lastY;
                const now = performance.now(), dt = Math.max(1, now-drag.time);
                drag.lastX = e.clientX;
                drag.lastY = e.clientY;
                drag.time = now;
                clearTimeout(drag.press);
                if (drag.node) return moveNode(drag.node, stepX, stepY);
                if (spatial) {
                    const dx = e.clientX-drag.x-x, dy = e.clientY-drag.y-y;
                    host.classList.add("steering");
                    if (drag.pan) {
                        panBy(stepX, stepY);
                    } else {
                        const previousYaw = yaw, previousPitch = pitch;
                        yaw = drag.yaw + dx*.008;
                        pitch = drag.pitch + dy*.008;
                        drag.vyaw = .6*drag.vyaw + .4*(yaw-previousYaw)/dt;
                        drag.vpitch = .6*drag.vpitch + .4*(pitch-previousPitch)/dt;
                    }
                    project();
                    draw();
                    return;
                }
                x = e.clientX-drag.x;
                y = e.clientY-drag.y;
                draw();
            };
            svg.onlostpointercapture = () => {
                host.classList.remove("dragging", "steering");
                if (!drag) return;
                clearTimeout(drag.press);
                drag.id = null;
                const released = drag;
                if (spatial && released.moved && !released.pan && !released.node && !reduced.matches &&
                    performance.now()-released.time < 90 && Math.hypot(released.vyaw, released.vpitch) > .0004)
                    spin(released.vyaw, released.vpitch);
            };
            svg.onauxclick = svg.onmousedown = e => { if (e.button === 1) e.preventDefault(); };
            svg.ondblclick = e => {
                if (lastPick && performance.now()-lastPick.time < 650) {
                    location.href = lastPick.page.href;
                    return;
                }
                if (!nodes.some(p => p.group.contains(e.target))) fit.onclick();
            };
        }
        function pull(p, q, strength) {
            const dx = (q.x-p.x)*strength, dy = (q.y-p.y)*strength;
            const dz = (q.z-p.z)*strength;
            p.dz += dz;
            q.dz -= dz;
            p.dx += dx;
            p.dy += dy;
            q.dx -= dx;
            q.dy -= dy;
        }
        select.onchange = () => visit(byUrl.get(select.value));
        scopeSelect.onchange = () => {
            finish();
            history.push(snapshot());
            nearby = scopeSelect.value !== "site";
            if (nearby) reach = Number(scopeSelect.value);
            render();
        };
        // The count on a tag matches what appears: if the selected page lacks the tag,
        // the best connected page with it becomes the pivot. Back returns to the old one.
        tagSelect.onchange = () => {
            finish();
            history.push(snapshot());
            tagFilter = tagSelect.value;
            if (tagFilter && !current.tags?.includes(tagFilter)) {
                current = pages.filter(p => p.tags?.includes(tagFilter))
                    .sort((a,b) => b.neighbors.size-a.neighbors.size || a.title.localeCompare(b.title))[0];
                highlighted = null;
            }
            render();
        };
        depth.onclick = () => {
            finish();
            const from = {zoom, x, y, morph};
            spatial = !spatial;
            render(null, null, from);
        };
        host.classList.add("appearing");
        render();
        setTimeout(() => host.classList.remove("appearing"), 1400);
        new ResizeObserver(() => resize()).observe(svg);
    }
})();
