(() => {
  const key = "mdms-theme";
  const saved = localStorage.getItem(key) || "light";
  document.documentElement.dataset.theme = saved;

  document.getElementById("themeBtn")?.addEventListener("click", () => {
    const next = document.documentElement.dataset.theme === "dark" ? "light" : "dark";
    document.documentElement.dataset.theme = next;
    localStorage.setItem(key, next);
  });

  document.getElementById("menuBtn")?.addEventListener("click", () => {
    document.body.classList.toggle("nav-open");
  });

  document.querySelectorAll("[data-chart]").forEach((canvas) => {
    if (!window.Chart) return;
    const spec = JSON.parse(canvas.getAttribute("data-chart"));
    new Chart(canvas, spec);
  });

  document.querySelectorAll("[data-confirm]").forEach((form) => {
    form.addEventListener("submit", (event) => {
      const message = form.getAttribute("data-confirm");
      if (message && !window.confirm(message)) {
        event.preventDefault();
      }
    });
  });
})();
