(() => {
    const prefersReducedMotion = () =>
        window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    const resetCard = (card) => {
        card.style.removeProperty("--rx");
        card.style.removeProperty("--ry");
        card.style.removeProperty("--px");
        card.style.removeProperty("--py");
        card.removeAttribute("data-tilting");
    };

    document.addEventListener("pointermove", (event) => {
        if (prefersReducedMotion()) return;
        const card = event.target instanceof Element ? event.target.closest("[data-tilt-card]") : null;
        if (!card) return;

        const rect = card.getBoundingClientRect();
        if (rect.width <= 0 || rect.height <= 0) return;

        const px = Math.min(Math.max((event.clientX - rect.left) / rect.width, 0), 1);
        const py = Math.min(Math.max((event.clientY - rect.top) / rect.height, 0), 1);

        const maxDeg = Number(card.getAttribute("data-tilt-max")) || 16;
        const ry = (px - 0.5) * (maxDeg * 2);
        const rx = (0.5 - py) * (maxDeg * 2);

        card.setAttribute("data-tilting", "true");
        card.style.setProperty("--px", `${(px * 100).toFixed(1)}%`);
        card.style.setProperty("--py", `${(py * 100).toFixed(1)}%`);
        card.style.setProperty("--rx", `${rx.toFixed(2)}deg`);
        card.style.setProperty("--ry", `${ry.toFixed(2)}deg`);
    }, { passive: true });

    document.addEventListener("pointerout", (event) => {
        const card = event.target instanceof Element ? event.target.closest("[data-tilt-card]") : null;
        if (!card) return;
        const related = event.relatedTarget instanceof Node ? event.relatedTarget : null;
        if (!related || !card.contains(related)) {
            resetCard(card);
        }
    });

    window.cbdexCopyText = async (text) => {
        try {
            if (navigator.clipboard && window.isSecureContext) {
                await navigator.clipboard.writeText(text);
                return true;
            }
            const input = document.createElement("textarea");
            input.value = text;
            input.style.position = "fixed";
            input.style.opacity = "0";
            document.body.appendChild(input);
            input.select();
            const ok = document.execCommand("copy");
            document.body.removeChild(input);
            return ok;
        } catch {
            return false;
        }
    };
})();
