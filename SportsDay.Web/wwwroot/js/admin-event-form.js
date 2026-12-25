document.addEventListener("DOMContentLoaded", () => {
    const scheduledTime = document.querySelector('input[type="datetime-local"]');
    const type = document.querySelector('select[name="Type"]');
    const record = document.querySelector('input[name="Record"]');

    if (scheduledTime) {
        scheduledTime.min = new Date().toISOString().slice(0, 16);
    }

    type?.addEventListener("change", () => {
        if (!record) return;
        const isDistance = type.value === "0";
        record.previousElementSibling.innerHTML = `<i class="bi bi-trophy me-2"></i>Current Record (${isDistance ? "Distance" : "Speed"})`;
        record.placeholder = isDistance ? "Enter distance record" : "Enter speed record";
    });
});
