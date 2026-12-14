// BiteRush - small helpers used by every page

// Cart buttons (+ / - / Add to cart) = forms with class "js-keep-scroll".
// They are sent in the background (fetch), so the page does NOT reload:
// the server answers with the same page, and we copy only the parts that changed
// (the page content, the cart number in the navbar, the success / error message).
document.addEventListener("submit", function (e) {
    var form = e.target;
    if (!form.classList || !form.classList.contains("js-keep-scroll") || e.defaultPrevented) {
        return;
    }
    if (!window.fetch || !window.DOMParser) {
        keepScrollAndSend(form);                       // very old browser -> normal submit
        return;
    }

    e.preventDefault();
    form.querySelectorAll("button").forEach(function (b) { b.disabled = true; });

    fetch(form.action, { method: "POST", body: new FormData(form), credentials: "same-origin" })
        .then(function (response) {
            // The server sent us to another page (e.g. Login after the session ended) -> go there
            if (!response.ok || new URL(response.url).pathname !== location.pathname) {
                location.href = response.url;
                return null;
            }
            return response.text();
        })
        .then(function (html) {
            if (html === null) {
                return;
            }
            var page = new DOMParser().parseFromString(html, "text/html");
            replacePart(page, "main");
            replacePart(page, ".br-cart__count");
            replacePart(page, ".br-toast");
        })
        .catch(function () {
            keepScrollAndSend(form);                   // network problem -> normal submit
        });
});

// Copy one part of the new page into the current page
function replacePart(page, selector) {
    var oldPart = document.querySelector(selector);
    var newPart = page.querySelector(selector);
    if (oldPart && newPart) {
        oldPart.replaceWith(newPart);
    }
}

// Normal submit that opens the page again at the same scroll position
function keepScrollAndSend(form) {
    sessionStorage.setItem("br-scroll", String(window.scrollY));
    form.submit();
}

window.addEventListener("load", function () {
    var y = sessionStorage.getItem("br-scroll");
    if (y !== null) {
        sessionStorage.removeItem("br-scroll");
        window.scrollTo(0, parseInt(y, 10));
    }
});

// Home: the navbar is transparent on top of the hero, and gets its blue background when the page is scrolled
function updateNavbar() {
    var nav = document.querySelector(".br-nav--overlay");
    if (nav) {
        nav.classList.toggle("br-nav--scrolled", window.scrollY > 10);
    }
}
window.addEventListener("scroll", updateNavbar);
document.addEventListener("DOMContentLoaded", updateNavbar);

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

// Eye button next to a password (Login, Register): show / hide the password.
// <button data-toggle-password="Password"> = the id of its input
document.addEventListener("click", function (e) {
    var button = e.target.closest ? e.target.closest("[data-toggle-password]") : null;
    if (!button) {
        return;
    }
    var input = document.getElementById(button.dataset.togglePassword);
    input.type = input.type === "password" ? "text" : "password";
});

