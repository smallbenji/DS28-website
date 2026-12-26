const copyLinkLabel = "Kopiér link";

for (const button of document.querySelectorAll("[data-copy-link]")) {
    const label = button.querySelector("span");
    button.hidden = false;
    button.addEventListener("click", async () => {
        try {
            await navigator.clipboard.writeText(location.href);
            label.textContent = "Linket er kopieret";
        } catch {
            label.textContent = "Kunne ikke kopiere";
        }

        setTimeout(() => { label.textContent = copyLinkLabel; }, 2500);
    });
}

for (const button of document.querySelectorAll("[data-print]")) {
    button.hidden = false;
    button.addEventListener("click", () => print());
}
