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
