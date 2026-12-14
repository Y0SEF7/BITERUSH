// BiteRush - small helpers used by every page

// Cart buttons (+ / - / Add to cart) reload the page.
// Forms with class "js-keep-scroll" remember the scroll position, so the page
// opens again at the same place instead of jumping to the top.
document.addEventListener("submit", function (e) {
    if (e.target.classList && e.target.classList.contains("js-keep-scroll")) {
        sessionStorage.setItem("br-scroll", String(window.scrollY));
    }
});

window.addEventListener("load", function () {
    var y = sessionStorage.getItem("br-scroll");
    if (y !== null) {
        sessionStorage.removeItem("br-scroll");
        window.scrollTo(0, parseInt(y, 10));
    }
});

// Forms with class "js-once" (Place order) can be sent only once:
// after the first click the buttons are disabled, so a double click doesn't send the form twice.
// (The server also refuses a second order for the same cart - see OrderService.PlaceOrderAsync)
document.addEventListener("submit", function (e) {
    var form = e.target;
    if (!form.classList || !form.classList.contains("js-once") || e.defaultPrevented) {
        return;
    }
    if (form.dataset.sent === "1") {
        e.preventDefault();
        return;
    }
    form.dataset.sent = "1";
    setTimeout(function () {
        form.querySelectorAll("button[type=submit]").forEach(function (b) { b.disabled = true; });
    }, 0);
});
