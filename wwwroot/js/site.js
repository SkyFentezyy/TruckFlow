document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll("label[for]").forEach(function (label) {
        var id = label.getAttribute("for");
        if (!id) return;
        var field = document.getElementById(id);
        if (!field) return;
        if (field.type === "hidden" || field.type === "checkbox" || field.type === "radio") return;
        if (label.querySelector(".req-mark")) return;

        var required = field.hasAttribute("data-val-required") || field.hasAttribute("required");
        if (!required) return;

        var mark = document.createElement("span");
        mark.className = "req-mark";
        mark.textContent = " *";
        label.appendChild(mark);
    });

    document.querySelectorAll("select.form-select").forEach(function (select) {
        if (select.dataset.comboReady === "1") return;
        if (select.multiple || select.size > 1) return;
        select.dataset.comboReady = "1";

        var options = Array.prototype.filter.call(select.options, function (option) {
            return !!option.value;
        });

        var wrapper = document.createElement("div");
        wrapper.className = "combo-wrap";
        select.parentNode.insertBefore(wrapper, select);
        wrapper.appendChild(select);

        var input = document.createElement("input");
        input.type = "text";
        input.className = "form-control combo-input";
        input.autocomplete = "off";
        input.placeholder = "Почніть вводити або оберіть зі списку";

        var menu = document.createElement("div");
        menu.className = "combo-menu";

        select.classList.add("combo-native");
        select.setAttribute("tabindex", "-1");
        wrapper.appendChild(input);
        wrapper.appendChild(menu);

        var items = [];
        var active = -1;

        function selectedOption() {
            return select.selectedIndex >= 0 ? select.options[select.selectedIndex] : null;
        }

        function syncFromSelect() {
            var option = selectedOption();
            input.value = option && option.value ? option.textContent.trim() : "";
        }

        function applyValue(option) {
            select.value = option ? option.value : "";
            input.value = option ? option.textContent.trim() : "";
            select.dispatchEvent(new Event("change", { bubbles: true }));
            select.dispatchEvent(new Event("blur", { bubbles: true }));
        }

        function exactOption(text) {
            var normalized = text.trim().toLowerCase();
            if (!normalized) return null;
            for (var i = 0; i < options.length; i++) {
                if (options[i].textContent.trim().toLowerCase() === normalized) return options[i];
            }
            return null;
        }

        function setActive(index) {
            if (!items.length) {
                active = -1;
                return;
            }
            active = Math.max(0, Math.min(index, items.length - 1));
            items.forEach(function (item, i) {
                item.classList.toggle("active", i === active);
            });
            items[active].scrollIntoView({ block: "nearest" });
        }

        function openMenu() {
            var query = input.value.trim().toLowerCase();
            var matches = options.filter(function (option) {
                return !query || option.textContent.trim().toLowerCase().indexOf(query) !== -1;
            });

            menu.innerHTML = "";
            items = [];
            active = -1;

            if (!matches.length) {
                closeMenu();
                return;
            }

            matches.forEach(function (option) {
                var item = document.createElement("div");
                item.className = "combo-option";
                item.textContent = option.textContent.trim();
                item.setAttribute("role", "option");
                item.addEventListener("mousedown", function (event) {
                    event.preventDefault();
                });
                item.addEventListener("click", function () {
                    applyValue(option);
                    closeMenu();
                    input.focus();
                });
                menu.appendChild(item);
                items.push(item);
            });

            var current = selectedOption();
            if (current && current.value) {
                var index = matches.indexOf(current);
                if (index >= 0) setActive(index);
            }

            menu.classList.add("open");
        }

        function closeMenu() {
            menu.classList.remove("open");
            items = [];
            active = -1;
        }

        input.addEventListener("focus", openMenu);
        input.addEventListener("click", openMenu);
        input.addEventListener("input", function () {
            var text = input.value.trim().toLowerCase();
            var match = exactOption(text);
            select.value = match ? match.value : "";
            openMenu();
        });

        input.addEventListener("keydown", function (event) {
            if (event.key === "ArrowDown") {
                event.preventDefault();
                if (!menu.classList.contains("open")) openMenu();
                else setActive(active + 1);
            } else if (event.key === "ArrowUp") {
                event.preventDefault();
                setActive(active - 1);
            } else if (event.key === "Enter") {
                if (menu.classList.contains("open") && active >= 0) {
                    event.preventDefault();
                    items[active].click();
                }
            } else if (event.key === "Escape") {
                closeMenu();
            }
        });

        input.addEventListener("blur", function () {
            window.setTimeout(function () {
                closeMenu();
                if (!select.value) input.value = "";
            }, 150);
        });

        document.addEventListener("mousedown", function (event) {
            if (!wrapper.contains(event.target)) closeMenu();
        });

        var label = select.id ? document.querySelector('label[for="' + select.id + '"]') : null;
        if (label) {
            label.addEventListener("click", function (event) {
                event.preventDefault();
                input.focus();
            });
        }

        select.addEventListener("change", syncFromSelect);
        syncFromSelect();
    });
});
