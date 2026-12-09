(() => {
  const key = "mdms-theme";
  const saved = localStorage.getItem(key) || "light";
  document.documentElement.dataset.theme = saved;

  document.querySelectorAll("[data-managed-field]").forEach((field) => {
    const fieldName = field.dataset.managedField;
    const message = fieldName === "name"
      ? "You cannot change Name. This credential is managed by the utility administrator."
      : fieldName === "phone"
        ? "You cannot change the Mobile Number. This credential is managed by the utility administrator."
        : "You cannot change Address. This credential is managed by the utility administrator.";

    field.addEventListener("click", () => window.alert(message));
    field.addEventListener("keydown", (event) => {
      if (event.key.length === 1 || event.key === "Backspace" || event.key === "Delete") {
        event.preventDefault();
        window.alert(message);
      }
    });
  });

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

  document.querySelectorAll('form[method="post"], form[method="POST"]').forEach((form) => {
    form.addEventListener("submit", (event) => {
      if (event.defaultPrevented || form.dataset.submitting === "true") return;
      const requiredName = form.dataset.requireChecked;
      if (requiredName && !form.querySelector(`input[name="${requiredName}"]:checked`)) {
        event.preventDefault();
        const validation = form.querySelector("[data-required-error]");
        if (validation) validation.hidden = false;
        return;
      }
      form.querySelector("[data-required-error]")?.setAttribute("hidden", "");
      form.dataset.submitting = "true";
      form.querySelectorAll('button[type="submit"], button:not([type])').forEach((button) => {
        button.disabled = true;
        button.dataset.originalText = button.textContent;
        button.textContent = "Working…";
      });
    });
  });

  document.querySelectorAll("[data-command-status]").forEach((tracker) => {
    const refreshButton = tracker.querySelector("[data-status-refresh]");
    const loading = tracker.querySelector("[data-status-loading]");
    const message = tracker.querySelector("[data-status-message]");
    const error = tracker.querySelector("[data-status-error]");
    const counts = tracker.querySelector("[data-status-counts]");
    const rows = tracker.querySelector("[data-command-rows]");
    let complete = tracker.dataset.complete === "true";
    let timer;

    const badgeClass = (status) => ({
      pending: "badge neutral",
      queued: "badge neutral",
      processing: "badge info",
      succeeded: "badge ok",
      failed: "badge bad"
    }[String(status || "").toLowerCase()] || "badge neutral");

    const render = (data) => {
      counts.replaceChildren();
      Object.entries(data.summary.statusCounts || {}).forEach(([status, count]) => {
        const item = document.createElement("div");
        item.dataset.countKey = status;
        const value = document.createElement("strong");
        value.textContent = count;
        const label = document.createElement("span");
        label.textContent = status;
        item.append(value, label);
        counts.append(item);
      });

      const existing = new Map(Array.from(rows.querySelectorAll("[data-command-id]"), (row) => [row.dataset.commandId, row]));
      (data.commands || []).forEach((command) => {
        let row = existing.get(command.id);
        if (!row) {
          row = document.createElement("tr");
          row.dataset.commandId = command.id;
          for (let i = 0; i < 5; i++) row.append(document.createElement("td"));
          rows.append(row);
        }
        const cells = row.cells;
        cells[0].textContent = command.meterId || "";
        cells[1].textContent = command.type || "";
        let badge = cells[2].querySelector("span");
        if (!badge) { badge = document.createElement("span"); cells[2].append(badge); }
        badge.className = badgeClass(command.status);
        badge.textContent = command.status || "Unknown";
        cells[3].textContent = command.attemptCount ?? 0;
        cells[4].textContent = command.error || command.result || "Waiting for worker";
      });

      complete = Boolean(data.complete);
      tracker.dataset.complete = String(complete);
      message.textContent = complete ? "All commands have finished." : "Checking for worker updates every 3 seconds.";
      if (data.checkedAt) message.dataset.checkedAt = data.checkedAt;
    };

    const refresh = async (manual = false) => {
      if (complete && !manual) return;
      clearTimeout(timer);
      loading.hidden = false;
      refreshButton.disabled = true;
      error.hidden = true;
      try {
        const response = await fetch(tracker.dataset.statusUrl, { headers: { "X-Requested-With": "XMLHttpRequest" }, credentials: "same-origin" });
        if (response.redirected) {
          const finalPath = new URL(response.url).pathname.toLowerCase();
          if (finalPath === "/login" || finalPath === "/accessdenied" || finalPath === "/notfound") { window.location.assign(response.url); return; }
        }
        const data = await response.json();
        if (response.status === 401) { window.location.assign("/Login"); return; }
        if (response.status === 403) { window.location.assign("/Login"); return; }
        if (!response.ok) throw new Error(data.message || "Status could not be refreshed.");
        render(data);
      } catch (exception) {
        error.textContent = exception.message || "Status could not be refreshed.";
        error.hidden = false;
      } finally {
        loading.hidden = true;
        refreshButton.disabled = false;
        if (!complete) timer = window.setTimeout(() => refresh(false), 3000);
      }
    };

    refreshButton?.addEventListener("click", () => refresh(true));
    if (!complete) timer = window.setTimeout(() => refresh(false), 3000);
  });
})();
