(() => {
    const deck = document.querySelector(".slide-deck");
    const viewport = deck.querySelector(".slide-viewport");
    const nextViewport = deck.querySelector(".slide-next");
    const slides = Array.from(viewport.children);
    const notes = deck.querySelector(".slide-notes");
    const controls = deck.querySelector(".slide-controls");
    const count = controls.querySelector(".slide-count");
    const progress = controls.querySelector("progress");
    const message = deck.querySelector(".slide-message");
    const blackoutButton = controls.querySelector('[data-action="blackout"]');
    const previous = controls.querySelector('[data-action="previous"]');
    const next = controls.querySelector('[data-action="next"]');
    const width = Number(deck.dataset.width);
    const height = Number(deck.dataset.height);
    const query = new URLSearchParams(location.search);
    const presenter = query.get("presenter") === "1";
    const origin = location.origin === "null" ? "*" : location.origin;
    const channel = "mdu-slides:" + location.pathname;
    const root = document.documentElement;
    const noteList = notes.querySelector(".slide-note-list");
    const noteReferences = notes.querySelector(".slide-note-references");
    const movedFootnotes = [];
    let ticket = presenter ? query.get("session") : null;
    if (!presenter) {
        try { ticket = sessionStorage.getItem(channel); } catch { }
    }
    let popup;
    let startedAt = Date.now();
    let current = -1;
    let preview;
    let blackout = false;
    let feedback = "";
    let fullscreenDialog;

    deck.style.setProperty("--slide-width", width + "px");
    deck.style.setProperty("--slide-height", height + "px");
    deck.style.setProperty("--slide-ratio", width + " / " + height);

    function send(data) {
        const peer = presenter ? window.opener : popup;
        if (peer && !peer.closed) peer.postMessage({ channel, ticket, ...data }, origin);
    }

    function sync() {
        send({ slide: current, blackout, startedAt, theme: root.dataset.theme });
    }

    function indexFromHash() {
        const match = /^#\/(\d+)$/.exec(location.hash);
        if (match) return Math.min(Number(match[1]) - 1, slides.length - 1);
        try {
            const target = document.getElementById(decodeURIComponent(location.hash.slice(1)));
            return slides.indexOf(target?.closest(".deck-slide"));
        } catch {
            return 0;
        }
    }

    function resize() {
        for (const stage of [viewport, nextViewport]) {
            const slide = stage.querySelector(".deck-slide:not([hidden])");
            if (!slide) continue;
            const scale = Math.min(stage.clientWidth / width, stage.clientHeight / height);
            slide.style.setProperty("--slide-scale", scale);
        }
        const slide = slides[current];
        const overflow = slide && (slide.scrollHeight > slide.clientHeight + 1 ||
            slide.scrollWidth > slide.clientWidth + 1);
        const status = feedback || (overflow ? "Content exceeds the slide canvas." : "");
        if (status !== message.textContent) message.textContent = status;
        if (message.hidden !== !status) message.hidden = !status;
    }

    const observer = new ResizeObserver(resize);
    observer.observe(viewport);
    observer.observe(nextViewport);

    function showNoteReferences(note) {
        for (const [definition, marker, value] of movedFootnotes.splice(0)) {
            marker.replaceWith(definition);
            if (value === null) definition.removeAttribute("value");
            else definition.setAttribute("value", value);
        }

        const seen = new Set();
        function collect(container) {
            for (const link of container.querySelectorAll("a.footnote-ref")) {
                const definition = document.getElementById(decodeURIComponent(link.hash.slice(1)));
                if (!definition || seen.has(definition)) continue;
                seen.add(definition);
                const marker = document.createComment("footnote position");
                const value = definition.getAttribute("value");
                const number = Number(definition.id.split(":").at(-1));
                definition.before(marker);
                if (Number.isInteger(number) && number > 0) definition.value = number;
                noteReferences.append(definition);
                movedFootnotes.push([definition, marker, value]);
                collect(definition);
            }
        }
        collect(note);
        noteReferences.hidden = !movedFootnotes.length;
    }

    function show(index, historyMode) {
        current = Math.max(0, Math.min(slides.length - 1, index));
        if (historyMode) {
            const hash = "#/" + (current + 1);
            if (location.hash !== hash) history[historyMode + "State"](null, "", hash);
        }

        // Keep the original SVG and heading IDs intact across both presenter panes.
        if (preview) viewport.append(preview);
        preview = presenter ? slides[current + 1] : undefined;
        if (preview) nextViewport.append(preview);
        nextViewport.hidden = !preview;
        slides.forEach((slide, i) => { slide.hidden = i !== current && slide !== preview; });
        Array.from(noteList.children).forEach((note, i) => { note.hidden = i !== current; });
        if (presenter) showNoteReferences(noteList.children[current]);
        count.textContent = (current + 1) + " / " + slides.length;
        progress.value = current + 1;
        previous.disabled = current === 0;
        next.disabled = current === slides.length - 1;
        feedback = "";
        observer.disconnect();
        observer.observe(viewport);
        observer.observe(nextViewport);
        observer.observe(slides[current].firstElementChild);
        resize();
    }

    function navigate(index, historyMode = "push") {
        show(index, historyMode);
        sync();
    }

    function setBlackout(value) {
        blackout = value;
        deck.classList.toggle("slide-blackout", value && !presenter);
        viewport.inert = value && !presenter;
        blackoutButton.setAttribute("aria-pressed", String(value));
    }

    function openPresenter() {
        if (presenter) return;
        if (popup && !popup.closed) {
            popup.focus();
            return;
        }
        const url = new URL(location.href);
        ticket ??= Array.from(crypto.getRandomValues(new Uint32Array(4)), value => value.toString(16).padStart(8, "0")).join("");
        try { sessionStorage.setItem(channel, ticket); } catch { }
        url.searchParams.set("presenter", "1");
        url.searchParams.set("session", ticket);
        url.hash = "#/" + (current + 1);
        startedAt = Date.now();
        popup = window.open(url, "mdu-presenter-" + ticket, "popup,width=1200,height=800");
        if (!popup) {
            feedback = "Allow pop-ups to open the presenter view.";
            resize();
        }
    }

    async function fullscreen() {
        if (fullscreenDialog?.open) {
            fullscreenDialog.close();
            return;
        }
        try {
            if (document.fullscreenElement === deck) await document.exitFullscreen();
            else await deck.requestFullscreen();
        } catch {
            const focused = document.activeElement;
            const dialog = document.createElement("dialog");
            dialog.className = "slide-fullscreen-dialog";
            dialog.setAttribute("aria-label", "Fullscreen presentation");
            deck.before(dialog);
            dialog.append(deck);
            fullscreenDialog = dialog;
            dialog.addEventListener("close", () => {
                dialog.before(deck);
                dialog.remove();
                fullscreenDialog = undefined;
                if (focused instanceof HTMLElement) focused.focus({ preventScroll: true });
            }, { once: true });
            dialog.showModal();
        }
    }

    const actions = {
        previous: () => navigate(current - 1),
        next: () => navigate(current + 1),
        jumpBack: () => navigate(current - 5),
        jumpForward: () => navigate(current + 5),
        first: () => navigate(0),
        last: () => navigate(slides.length - 1),
        presenter: openPresenter,
        fullscreen,
        controls: () => {
            if (!controls.hidden && controls.contains(document.activeElement)) deck.focus({ preventScroll: true });
            controls.hidden = !controls.hidden;
        },
        blackout: () => { setBlackout(!blackout); sync(); }
    };

    controls.addEventListener("click", event => {
        const action = event.target.closest("button")?.dataset.action;
        if (action) actions[action]();
    });

    const keys = new Map([
        ["ArrowRight", "next"], ["ArrowDown", "next"], ["PageDown", "next"],
        ["ArrowLeft", "previous"], ["ArrowUp", "previous"], ["PageUp", "previous"],
        ["Home", "first"], ["End", "last"],
        ["f", "fullscreen"], ["s", "presenter"], ["p", "controls"], ["b", "blackout"], [".", "blackout"]
    ]);
    const arrows = new Set(["ArrowRight", "ArrowDown", "ArrowLeft", "ArrowUp"]);

    document.addEventListener("keydown", event => {
        if (event.defaultPrevented || event.isComposing || event.ctrlKey ||
            document.querySelector("dialog[open]:not(.slide-fullscreen-dialog)") ||
            event.target.closest('input, textarea, select, [contenteditable], [role="slider"], video, audio')) return;
        if ((event.altKey || event.metaKey) && (event.shiftKey || (event.altKey && event.metaKey) || !arrows.has(event.key))) return;
        const space = event.key === " ";
        if (space && event.target.closest("button, a, summary, [role=button]")) return;
        let action = space ? (event.shiftKey ? "previous" : "next") : keys.get(event.key.toLowerCase()) ?? keys.get(event.key);
        if (!action) return;
        if (event.altKey) action = action === "previous" ? "jumpBack" : "jumpForward";
        if (event.metaKey) action = action === "previous" ? "first" : "last";
        event.preventDefault();
        if (!event.repeat || action === "next" || action === "previous") actions[action]();
    });

    window.addEventListener("hashchange", () => {
        if (location.hash === "#top") return;
        const index = indexFromHash();
        if (index >= 0 || !location.hash) navigate(index, /^#\//.test(location.hash) ? "replace" : null);
    });

    window.addEventListener("message", event => {
        if (event.origin !== location.origin || !ticket || event.data?.ticket !== ticket ||
            event.data.channel !== channel) return;
        if (!presenter && (event.data.ready || event.data.presence)) {
            if (!popup || popup.closed) {
                popup = event.source;
                if (Number.isFinite(event.data.startedAt)) startedAt = event.data.startedAt;
                setBlackout(event.data.blackout === true);
                sync();
            } else if (event.data.ready && event.source === popup) {
                sync();
            }
            return;
        }
        if (event.source !== (presenter ? window.opener : popup)) return;
        if (!Number.isInteger(event.data.slide)) return;
        startedAt = event.data.startedAt;
        if (["auto", "dark", "light"].includes(event.data.theme)) root.dataset.theme = event.data.theme;
        setBlackout(event.data.blackout === true);
        show(event.data.slide, "replace");
    });

    show(indexFromHash(), /^#\//.test(location.hash) ? "replace" : null);
    if (presenter) {
        root.classList.add("slide-presenter");
        notes.hidden = false;
        controls.querySelector(".slide-timing").hidden = false;
        controls.querySelector('[data-action="presenter"]').hidden = true;
        const elapsed = controls.querySelector(".slide-elapsed");
        const clock = controls.querySelector(".slide-clock");
        const format = new Intl.DateTimeFormat(undefined, { hour: "numeric", minute: "2-digit", second: "2-digit" });
        function tick() {
            const now = new Date();
            const seconds = Math.max(0, Math.floor((now.getTime() - startedAt) / 1000));
            elapsed.textContent = Math.floor(seconds / 60) + ":" + String(seconds % 60).padStart(2, "0");
            clock.textContent = format.format(now);
        }
        tick();
        setInterval(tick, 1000);
        send({ ready: true });
        setInterval(() => send({ presence: true, startedAt, blackout }), 1000);
    } else {
        new MutationObserver(sync).observe(root, { attributes: true, attributeFilter: ["data-theme"] });
    }
})();
