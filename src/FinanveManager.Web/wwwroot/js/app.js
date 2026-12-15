// ОАО «МАПИД» — интерактивность оболочки веб-клиента:
// навигация «меню → раздел → меню», Esc как «Назад» и мягкие появления.
(function () {
  "use strict";

  // Esc возвращает в главное меню, но не мешает работе с полями ввода.
  document.addEventListener("keydown", function (event) {
    if (event.key !== "Escape" || event.altKey || event.ctrlKey || event.metaKey) return;

    var target = event.target;
    if (target && target.closest) {
      if (target.closest("input, textarea, select, [contenteditable='true']")) return;
      if (target.closest("dialog[open], .modal, .popup")) return;
    }

    var back = document.querySelector("[data-back-link]");
    if (!back) return;

    var href = back.getAttribute("href");
    if (href) {
      event.preventDefault();
      window.location.href = href;
    }
  });

  // Тень верхней панели появляется только при прокрутке — интерфейс остаётся чистым.
  var bar = document.querySelector(".webbar");
  if (bar) {
    var sync = function () {
      bar.classList.toggle("is-scrolled", window.scrollY > 6);
    };
    window.addEventListener("scroll", sync, { passive: true });
    sync();
  }

  // Плавное скрытие информационных сообщений.
  document.querySelectorAll(".alert-success, .alert-info").forEach(function (alert) {
    window.setTimeout(function () {
      alert.style.transition = "opacity .4s ease, transform .4s ease";
      alert.style.opacity = "0";
      alert.style.transform = "translateY(-4px)";
      window.setTimeout(function () { alert.remove(); }, 420);
    }, 7000);
  });

  // Живой поиск по таблице там, где серверная фильтрация исказила бы сводные KPI.
  // Разметка: <input data-live-filter="#tableId" data-live-count="#counterId">.
  document.querySelectorAll("[data-live-filter]").forEach(function (input) {
    var target = document.querySelector(input.getAttribute("data-live-filter"));
    if (!target) return;

    var isTable = target.tagName === "TABLE";
    var rows = Array.prototype.slice.call(
      isTable ? target.querySelectorAll("tbody tr") : target.querySelectorAll("[data-live-item]")
    );
    var counter = input.getAttribute("data-live-count")
      ? document.querySelector(input.getAttribute("data-live-count"))
      : null;

    var apply = function () {
      var term = input.value.trim().toLowerCase();
      var shown = 0;
      rows.forEach(function (row) {
        var match = !term || row.textContent.toLowerCase().indexOf(term) >= 0;
        row.hidden = !match;
        if (match) shown++;
      });
      if (counter) counter.textContent = shown;
    };

    input.addEventListener("input", apply);
    input.addEventListener("search", apply);
  });

  // Сворачиваемые карточки: запоминаем состояние в рамках сессии и раскрываем
  // секцию, на которую ведёт якорь после перехода по страницам реестра.
  var collapsibles = document.querySelectorAll("details.card.collapsible[id]");
  if (collapsibles.length > 0) {
    var storageKey = "fm-collapse:";
    collapsibles.forEach(function (details) {
      try {
        var saved = window.sessionStorage.getItem(storageKey + details.id);
        var forceOpen = details.hasAttribute("open");
        if (saved === "1") details.open = true;
        else if (saved === "0" && !forceOpen) details.open = false;
      } catch (e) { /* приватный режим — состояние просто не запоминается */ }

      details.addEventListener("toggle", function () {
        try {
          window.sessionStorage.setItem(storageKey + details.id, details.open ? "1" : "0");
        } catch (e) { /* игнорируем недоступность хранилища */ }
      });
    });
  }

  if (window.location.hash) {
    var anchor = null;
    try {
      anchor = document.querySelector(window.location.hash);
    } catch (e) { anchor = null; }
    if (anchor) {
      var parentDetails = anchor.closest("details");
      if (parentDetails) {
        parentDetails.open = true;
        try { window.sessionStorage.setItem("fm-collapse:" + parentDetails.id, "1"); } catch (e) { /* ок */ }
      }
      if (typeof anchor.scrollIntoView === "function") {
        anchor.scrollIntoView({ block: "start" });
      }
    }
  }

  // Клавиатурная навигация по плиткам главного меню: стрелки двигают фокус.
  var tiles = Array.prototype.slice.call(document.querySelectorAll(".tiles .tile"));
  if (tiles.length > 0) {
    document.addEventListener("keydown", function (event) {
      if (event.key !== "ArrowRight" && event.key !== "ArrowLeft" &&
          event.key !== "ArrowDown" && event.key !== "ArrowUp") return;

      var index = tiles.indexOf(document.activeElement);
      if (index < 0) return;

      var step = (event.key === "ArrowRight" || event.key === "ArrowDown") ? 1 : -1;
      var next = tiles[(index + step + tiles.length) % tiles.length];
      if (!next) return;

      event.preventDefault();
      next.focus();
    });
  }
})();
