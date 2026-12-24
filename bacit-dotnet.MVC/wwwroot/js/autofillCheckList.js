// /wwwroot/js/autofillCheckList.js
document.addEventListener("DOMContentLoaded", () => {
    const btn = document.getElementById("autofillCheckList");
    if (!btn) return;

    btn.addEventListener("click", () => {
        const form = btn.form;

        // Alle sjekkpunkter settes til "OK", bortsett fra disse
        const exceptions = {
            BrakeCheck: "bør_skiftes",
            HoseCheck: "Defekt",
            RadioCheck: "bør_skiftes"
        };

        form.querySelectorAll('input[type="radio"]').forEach((radio) => {
            radio.checked = radio.value === (exceptions[radio.name] ?? "OK");
        });

        const data = {
            Freeform: "Bremser og radio bør skiftes. Slange er defekt.",
            Sign: "Test Reparatør",
            CompletionDate: new Date().toISOString().substring(0, 10) // yyyy-MM-dd
        };

        Object.entries(data).forEach(([name, value]) => {
            form.elements[name].value = value;
        });
    });
});
