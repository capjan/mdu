(() => {
    const locale = document.body.dataset.tableSort;
    const collator = locale && new Intl.Collator(locale, { numeric: true });
    const createNumberParser = locale => {
        const format = new Intl.NumberFormat(locale, { useGrouping: true });
        const parts = format.formatToParts(12345.6);
        const group = parts.find(part => part.type === "group")?.value;
        const decimal = parts.find(part => part.type === "decimal").value;
        const digits = Array.from({ length: 10 }, (_, i) => format.format(i));
        const normalize = text => text.replace(/\p{Nd}/gu, digit =>
            digits.includes(digit) ? digits.indexOf(digit) : digit);

        return text => {
            text = normalize(text).replace(/^[\u061c\u200e\u200f]/, "").replace(/^−/, "-");
            if (group && !group.trim()) text = text.replace(/[ \u00a0\u202f]/g, group);
            if (group && text.includes(group)) {
                // Only strip valid grouping. Dotted versions such as 1.10.2 are text.
                const integer = text.split(decimal)[0].replace(/^[+-]/, "");
                const plain = integer.replaceAll(group, "");
                if (!/^\d+$/.test(plain) || !Number.isFinite(Number(plain)) ||
                    normalize(format.format(BigInt(plain))) !== integer) return NaN;
                text = text.replace(integer, plain);
            }
            if (decimal !== "." && text.includes(".")) return NaN;
            const value = text.replace(decimal, ".");
            return /^[+-]?(?:\d+\.?\d*|\.\d+)$/.test(value) ? Number(value) : NaN;
        };
    };
    const number = locale && createNumberParser(locale);

    const sortRows = (rows, index, descending) => {
        const entries = rows.map(row => {
            const text = row.cells[index].textContent.trim();
            return { row, text, missing: /^[-–—]?$/.test(text), value: number(text) };
        });
        // Choose one comparison for the whole column. ISO calendar dates sort in lexical order.
        const numeric = entries.every(item => item.missing || Number.isFinite(item.value));
        entries.sort((a, b) => {
            if (a.missing || b.missing) return Number(a.missing) - Number(b.missing);
            const order = numeric ? a.value - b.value : collator.compare(a.text, b.text);
            return descending ? -order : order;
        });
        return entries.map(item => item.row);
    };

    const enableSorting = table => {
        if (table.tHead?.rows.length !== 1 || table.tBodies.length !== 1) return;
        const headers = Array.from(table.tHead.rows[0].cells);
        const body = table.tBodies[0];
        const rows = Array.from(body.rows);
        // Spanning cells can tie adjacent rows together or shift column indices.
        if (rows.length < 2 || headers.length === 0 || Array.from(table.rows).some(row =>
            row.cells.length !== headers.length || Array.from(row.cells).some(cell =>
                cell.rowSpan !== 1 || cell.colSpan !== 1))) return;

        const controls = document.createElement("div");
        controls.className = "table-sort-controls";
        const column = document.createElement("select");
        column.setAttribute("aria-label", "Sort by");
        column.add(new Option("Original order", "-1"));
        const direction = document.createElement("select");
        direction.setAttribute("aria-label", "Sort direction");
        direction.add(new Option("Ascending", "ascending"));
        direction.add(new Option("Descending", "descending"));
        direction.disabled = true;
        controls.append(column, direction);
        table.parentElement.before(controls);

        const apply = () => {
            const index = Number(column.value);
            direction.disabled = index < 0;
            headers.forEach(header => header.removeAttribute("aria-sort"));
            if (index >= 0) headers[index].setAttribute("aria-sort", direction.value);
            const ordered = index < 0 ? rows : sortRows(rows, index, direction.value === "descending");
            for (const row of ordered) body.append(row);
        };
        column.addEventListener("change", () => {
            direction.value = "ascending";
            apply();
        });
        direction.addEventListener("change", apply);

        table.classList.add("sortable-table");
        headers.forEach((header, index) => {
            const label = header.textContent.trim() || `Column ${index + 1}`;
            column.add(new Option(label, String(index)));
            for (const row of rows) row.cells[index].dataset.column = label;
            const button = document.createElement("button");
            button.type = "button";
            button.className = "table-sort";
            button.setAttribute("aria-label", `Sort by ${label}`);
            button.addEventListener("click", () => {
                direction.value = header.getAttribute("aria-sort") === "ascending" ? "descending" : "ascending";
                column.value = String(index);
                apply();
            });
            header.append(button);
        });
    };

    const updateScrollableTable = (wrapper) => {
        if (wrapper.scrollWidth > wrapper.clientWidth) {
            const headers = wrapper.querySelector("thead")?.innerText.replace(/\s+/g, " ").trim();
            wrapper.setAttribute("tabindex", "0");
            wrapper.setAttribute("role", "region");
            wrapper.setAttribute("aria-label", headers ? `Scrollable table: ${headers}` : "Scrollable table");
        } else {
            wrapper.removeAttribute("tabindex");
            wrapper.removeAttribute("role");
            wrapper.removeAttribute("aria-label");
        }
    };

    const observer = new ResizeObserver((entries) => {
        entries.forEach(({ target }) => {
            const wrapper = target.closest(".table-wrapper");
            if (wrapper) updateScrollableTable(wrapper);
        });
    });
    document.querySelectorAll(".table-wrapper").forEach((wrapper) => {
        observer.observe(wrapper);
        const table = wrapper.querySelector("table");
        if (locale && table?.parentElement === wrapper) enableSorting(table);
        if (table) observer.observe(table);
        updateScrollableTable(wrapper);
    });
})();
