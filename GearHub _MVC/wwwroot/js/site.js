// =============================================================================
// GearHub JavaScript (Stage 6)
//
// Plain JavaScript, no libraries. Every feature first checks that its HTML is on
// the page, so this one file can be loaded on every page (see _Layout.cshtml).
//
//   1. Catalog filters  : category buttons + search box + "Showing X of Y"
//   2. Price calculator : the day counter and the total on the check-out slip
//   3. Photo preview    : shows the picked photo before the form is sent
//   4. Photo check      : refuses wrong file types and files over 2 MB
//   5. Confirmations    : "Are you sure?" before saving, deleting, booking...
//
// The other form checks (required fields, phone number, passwords match...)
// come from ASP.NET's built-in client validation (_ValidationScriptsPartial),
// which reads the [Required], [Range]... attributes of the ViewModels.
// The server checks everything again: JavaScript only gives faster feedback.
// =============================================================================

document.addEventListener("DOMContentLoaded", function () {
    setUpCatalogFilters();
    setUpPriceCalculator();
    setUpPhotoInputs();
    setUpConfirmations();
});


// -----------------------------------------------------------------------------
// 1. Catalog filters (Catalog page and the Admin's Equipment page)
// -----------------------------------------------------------------------------
function setUpCatalogFilters() {
    var filters = document.getElementById("catalogFilters");
    var grid = document.getElementById("catalogGrid");
    if (!filters || !grid) return; // not on this page

    var chips = filters.querySelectorAll(".filter-button");
    var searchBox = document.getElementById("catalogSearch");
    var countText = document.getElementById("catalogCount");
    var noResults = document.getElementById("catalogNoResults");
    var resetButton = document.getElementById("catalogReset");
    var items = grid.children; // one card column (or table row) per item

    var selectedCategory = "all";

    // Show the items that match BOTH the category and the search text.
    function applyFilters() {
        var searchText = searchBox.value.trim().toLowerCase();
        var shown = 0;

        for (var i = 0; i < items.length; i++) {
            var item = items[i];
            var categoryOk = selectedCategory === "all" || item.dataset.categoryId === selectedCategory;
            var searchOk = item.dataset.search.indexOf(searchText) !== -1;

            item.hidden = !(categoryOk && searchOk);
            if (!item.hidden) shown++;
        }

        countText.textContent = "Showing " + shown + " of " + items.length + " items";
        noResults.hidden = shown > 0;

        // On the Admin page the items are table rows: hide the empty table too.
        var table = grid.closest(".data-table-box");
        if (table) table.hidden = shown === 0;
    }

    function selectCategory(categoryId) {
        selectedCategory = categoryId;
        chips.forEach(function (chip) {
            // aria-pressed tells screen readers (and our CSS) which button is on.
            chip.setAttribute("aria-pressed", chip.dataset.categoryId === categoryId ? "true" : "false");
        });
        applyFilters();
    }

    chips.forEach(function (chip) {
        chip.addEventListener("click", function () {
            selectCategory(chip.dataset.categoryId);
        });
    });

    // "input" fires on every key press, so the list updates while typing.
    searchBox.addEventListener("input", applyFilters);

    if (resetButton) {
        resetButton.addEventListener("click", function () {
            searchBox.value = "";
            selectCategory("all");
        });
    }

    // A link like /Equipment?category=2 (the category tiles on the home page)
    // opens the catalog with that category already selected.
    var categoryFromLink = new URLSearchParams(window.location.search).get("category");
    var chipExists = categoryFromLink && filters.querySelector('.filter-button[data-category-id="' + categoryFromLink + '"]');
    selectCategory(chipExists ? categoryFromLink : "all");
}


// -----------------------------------------------------------------------------
// 2. Price calculator on the check-out slip (item details page)
//    Same rules as Models/Pricing.cs. The server recalculates the real price.
// -----------------------------------------------------------------------------
function setUpPriceCalculator() {
    var slip = document.getElementById("checkoutSlip");
    var form = document.getElementById("bookingForm");
    if (!slip || !form) return; // item is booked, in maintenance, or not on this page

    // The numbers come from data-* attributes written by the Razor view.
    var pricePerDay = parseFloat(slip.dataset.pricePerDay);
    var discountFromDays = parseInt(slip.dataset.discountFrom, 10);
    var discountRate = parseFloat(slip.dataset.discountRate);

    var daysInput = document.getElementById("days");
    var minDays = parseInt(daysInput.min, 10);
    var maxDays = parseInt(daysInput.max, 10);
    var daysError = document.getElementById("daysError");

    // "1250.5" -> "1,250.5 EGP" (same look as Pricing.Format on the server)
    function formatPrice(amount) {
        return amount.toLocaleString("en-US", { maximumFractionDigits: 2 }) + " EGP";
    }

    // Today + days -> "23 Dec 2026"
    function returnDate(days) {
        var date = new Date();
        date.setDate(date.getDate() + days);
        return date.toLocaleDateString("en-GB", { day: "numeric", month: "short", year: "numeric" });
    }

    // Returns the number of days, or null when the box holds something invalid.
    function readDays() {
        var text = daysInput.value.trim();
        var days = Number(text);
        if (text === "" || !Number.isInteger(days) || days < minDays || days > maxDays) return null;
        return days;
    }

    function updateSlip() {
        var days = readDays();

        if (days === null) {
            daysError.textContent = "Choose between " + minDays + " and " + maxDays + " days.";
            daysError.hidden = false;
            return;
        }
        daysError.hidden = true;

        var subtotal = pricePerDay * days;
        var discount = days >= discountFromDays ? subtotal * discountRate : 0;
        var total = Math.round((subtotal - discount) * 100) / 100;

        document.getElementById("slipReturn").textContent = returnDate(days);
        document.getElementById("slipSubtotalLabel").textContent =
            formatPrice(pricePerDay) + " × " + days + (days === 1 ? " day" : " days");
        document.getElementById("slipSubtotal").textContent = formatPrice(subtotal);
        document.getElementById("slipDiscountRow").hidden = discount === 0;
        document.getElementById("slipDiscount").textContent = "−" + formatPrice(discount);
        document.getElementById("slipTotal").textContent = formatPrice(total);
    }

    // The − and + buttons
    slip.querySelectorAll("[data-step]").forEach(function (button) {
        button.addEventListener("click", function () {
            var days = readDays() || minDays;
            days = days + parseInt(button.dataset.step, 10);
            days = Math.min(maxDays, Math.max(minDays, days)); // keep it between 1 and 30
            daysInput.value = days;
            updateSlip();
        });
    });

    daysInput.addEventListener("input", updateSlip);

    // Don't send the form with a wrong number of days.
    form.addEventListener("submit", function (event) {
        // Visitors see a "Log in to book" link instead of a submit button,
        // but pressing Enter in the box would still try to send the form.
        if (form.dataset.guest === "true") {
            event.preventDefault();
            return;
        }
        if (readDays() === null) {
            event.preventDefault();
            updateSlip();
            daysInput.focus();
        }
    });

    updateSlip();
}


// -----------------------------------------------------------------------------
// 3 + 4. Photo inputs: check the file, then show a preview
//    Works for every <input type="file" data-preview="id-of-preview-box">.
// -----------------------------------------------------------------------------
function setUpPhotoInputs() {
    var allowedTypes = ["image/jpeg", "image/png", "image/webp"];
    var maxBytes = 2 * 1024 * 1024; // 2 MB, same limit as Helpers/ImageHelper.cs

    document.querySelectorAll('input[type="file"][data-preview]').forEach(function (input) {
        var previewBox = document.getElementById(input.dataset.preview);
        // The <span asp-validation-for="..."> next to the input shows our message.
        var messageBox = document.querySelector('[data-valmsg-for="' + input.name + '"]');
        var originalPreview = previewBox.innerHTML; // to put back if the file is refused

        function showMessage(text) {
            if (!messageBox) return;
            messageBox.textContent = text;
            messageBox.className = text ? "field-validation-error" : "field-validation-valid";
        }

        input.addEventListener("change", function () {
            var file = input.files[0];
            showMessage("");

            if (!file) {
                previewBox.innerHTML = originalPreview;
                previewBox.hidden = previewBox.dataset.hideWhenEmpty === "true";
                return;
            }

            if (allowedTypes.indexOf(file.type) === -1) {
                showMessage("Only JPG, PNG or WEBP images are allowed.");
                input.value = ""; // clear the wrong file
                previewBox.innerHTML = originalPreview;
                return;
            }

            if (file.size > maxBytes) {
                showMessage("The image must be 2 MB or smaller.");
                input.value = "";
                previewBox.innerHTML = originalPreview;
                return;
            }

            // URL.createObjectURL makes a temporary link to the file on this computer,
            // so the browser can show it without uploading anything.
            var img = document.createElement("img");
            img.src = URL.createObjectURL(file);
            img.alt = "Preview of the chosen photo";
            previewBox.innerHTML = "";
            previewBox.appendChild(img);
            previewBox.hidden = false;
        });
    });
}


// -----------------------------------------------------------------------------
// 5. Confirmations: "Are you sure?"
//
// Any form with a data-confirm="..." attribute asks that question before it is
// sent. Example (Views/Equipment/Delete.cshtml):
//     <form asp-action="Delete" method="post" data-confirm="Are you sure ...?">
// OK sends the form. Cancel stops it, and nothing changes.
// -----------------------------------------------------------------------------
function setUpConfirmations() {
    // One listener on the whole page catches the submit of every form.
    // It runs AFTER the form's own checks (validation, the day counter), so the
    // question only appears when the form is really about to be sent.
    document.addEventListener("submit", function (event) {
        var form = event.target;
        var question = form.getAttribute("data-confirm");

        if (!question) return;              // this form doesn't ask
        if (event.defaultPrevented) return; // a check already stopped it (e.g. a required field is empty)

        if (!confirm(question)) {
            event.preventDefault();         // the user clicked Cancel
        }
    });
}
