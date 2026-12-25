document.addEventListener("DOMContentLoaded", () => {
    const selectAll = document.getElementById("selectAll");
    const classes = document.querySelectorAll(".class-select");
    const genders = document.querySelectorAll(".gender-select");
    const templates = document.querySelectorAll(".template-checkbox");
    const importButton = document.getElementById("importSelectedBtn");
    const selectedCount = document.getElementById("selectedCount");

    const update = () => {
        const checked = document.querySelectorAll(".template-checkbox:checked").length;
        selectedCount.textContent = checked;
        importButton.disabled = checked === 0;
        genders.forEach(box => sync(box, `.template-checkbox[data-class="${box.dataset.class}"][data-gender="${box.dataset.gender}"]`));
        classes.forEach(box => sync(box, `.template-checkbox[data-class="${box.dataset.class}"]`));
        sync(selectAll, ".template-checkbox");
    };
    const sync = (box, selector) => {
        const children = document.querySelectorAll(selector);
        const checked = document.querySelectorAll(`${selector}:checked`);
        box.checked = children.length > 0 && children.length === checked.length;
        box.indeterminate = checked.length > 0 && checked.length < children.length;
    };
    const setChildren = (selector, checked) => document.querySelectorAll(selector).forEach(box => { box.checked = checked; });

    selectAll?.addEventListener("change", () => { templates.forEach(box => { box.checked = selectAll.checked; }); update(); });
    classes.forEach(box => box.addEventListener("change", () => { setChildren(`.template-checkbox[data-class="${box.dataset.class}"]`, box.checked); update(); }));
    genders.forEach(box => box.addEventListener("change", () => { setChildren(`.template-checkbox[data-class="${box.dataset.class}"][data-gender="${box.dataset.gender}"]`, box.checked); update(); }));
    templates.forEach(box => box.addEventListener("change", update));
    update();
});
