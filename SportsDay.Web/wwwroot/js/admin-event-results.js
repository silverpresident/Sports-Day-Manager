document.querySelectorAll("tbody tr").forEach(row => {
    const statuses = [".IsDisqualified", ".IsDNF", ".IsDNS"]
        .map(suffix => row.querySelector(`input[name$="${suffix}"]`));
    const values = [".Placement", ".SpeedOrDistance"]
        .map(suffix => row.querySelector(`input[name$="${suffix}"]`));

    statuses.forEach(changed => changed?.addEventListener("change", () => {
        if (!changed.checked) return;
        statuses.forEach(status => { if (status !== changed) status.checked = false; });
        values.forEach(value => { if (value) value.value = ""; });
    }));
    values.forEach(value => value?.addEventListener("input", () => {
        if (value.value) statuses.forEach(status => { if (status) status.checked = false; });
    }));
});

document.querySelector('button[value="publish"]')?.addEventListener("click", event => {
    if (!confirm("Are you sure you want to publish these results? This will mark the event as completed.")) {
        event.preventDefault();
    }
});
