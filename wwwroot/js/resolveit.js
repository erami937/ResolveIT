(function () {
  "use strict";

  const sidebarToggle = document.querySelector("[data-sidebar-toggle]");
  if (sidebarToggle) {
    sidebarToggle.addEventListener("click", function () {
      if (window.innerWidth >= 992) {
        document.body.classList.toggle("resolveit-sidebar-collapsed");
    } else {
      document.body.classList.toggle("resolveit-mobile-sidebar-open");
      }
    });
  }

  const sidebarBackdrop = document.querySelector("[data-sidebar-backdrop]");
  if (sidebarBackdrop) {
  sidebarBackdrop.addEventListener("click", function () {
    document.body.classList.remove("resolveit-mobile-sidebar-open");
  });
  }

  document.querySelectorAll("[data-password-toggle]").forEach(function (button) {
    button.addEventListener("click", function () {
      const input = document.getElementById(button.dataset.passwordToggle);
      if (!input) {
        return;
      }

      const showPassword = input.type === "password";
      input.type = showPassword ? "text" : "password";
      button.textContent = showPassword ? "Hide" : "Show";
      button.setAttribute("aria-label", showPassword ? "Hide password" : "Show password");
    });
  });

  document.querySelectorAll("[data-file-input]").forEach(function (input) {
    const output = document.querySelector(
      "[data-file-output='" + input.dataset.fileInput + "']");

    input.addEventListener("change", function () {
      if (!output) {
        return;
      }

      const files = Array.from(input.files || []);
      output.textContent = files.length === 0
        ? "No files selected"
        : files.map(function (file) {
            return file.name + " (" + Math.ceil(file.size / 1024) + " KB)";
          }).join(", ");
    });

    document.querySelectorAll("[data-dropzone]").forEach(function (dropzone) {
      const input = document.querySelector(
        "[data-file-input='" + dropzone.dataset.dropzone + "']");

      ["dragenter", "dragover"].forEach(function (eventName) {
        dropzone.addEventListener(eventName, function (event) {
          event.preventDefault();
          dropzone.classList.add("resolveit-dropzone-active");
        });
      });

      ["dragleave", "drop"].forEach(function (eventName) {
        dropzone.addEventListener(eventName, function (event) {
          event.preventDefault();
          dropzone.classList.remove("resolveit-dropzone-active");
        });
      });

      dropzone.addEventListener("drop", function (event) {
        if (!input || !event.dataTransfer) {
          return;
        }

        input.files = event.dataTransfer.files;
        input.dispatchEvent(new Event("change", { bubbles: true }));
      });
    });
  });

  document.querySelectorAll("[data-table-search]").forEach(function (input) {
    input.addEventListener("input", function () {
      applyTableFilters(input.dataset.tableSearch);
    });
  });

  document.querySelectorAll("[data-table-filter]").forEach(function (select) {
    select.addEventListener("change", function () {
      applyTableFilters(select.dataset.tableFilter);
    });
  });

  function applyTableFilters(tableId) {
    const table = document.getElementById(tableId);
    if (!table) {
      return;
    }

    const searchInput = document.querySelector(
      "[data-table-search='" + tableId + "']");
    const statusSelect = document.querySelector(
      "[data-table-filter='" + tableId + "']");
    const query = searchInput ? searchInput.value.trim().toLowerCase() : "";
    const status = statusSelect ? statusSelect.value : "";

    table.querySelectorAll("[data-table-row]").forEach(function (row) {
      const matchesSearch = !query ||
        (row.dataset.search || "").includes(query);
      const matchesStatus = !status ||
        (row.dataset.status || "") === status;
      row.hidden = !(matchesSearch && matchesStatus);
    });
  }
})();
