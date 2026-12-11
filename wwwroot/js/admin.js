// ======================================
// PAGE LOADER ANIMATION
// ======================================

window.addEventListener("load", () => {

    document.body.style.opacity = "1";

});


// ======================================
// PROFILE IMAGE CLICK
// ======================================

const profile = document.querySelector(".profile");
const profileMenu = document.querySelector(".profile-menu");

if (profile && profileMenu) {

    profile.addEventListener("click", function (e) {

        e.stopPropagation();

        profileMenu.style.display =
            profileMenu.style.display === "block"
                ? "none"
                : "block";
    });

    document.addEventListener("click", function () {

        profileMenu.style.display = "none";

    });

}


// ======================================
// ACTIVE MENU
// ======================================

const currentUrl = window.location.pathname.toLowerCase();

document.querySelectorAll(".menu a").forEach(link => {

    if (currentUrl.includes(link.getAttribute("href"))) {

        link.classList.add("active");

    }

});


// ======================================
// CARD HOVER EFFECT
// ======================================

document.querySelectorAll(".card-box").forEach(card => {

    card.addEventListener("mousemove", e => {

        const rect = card.getBoundingClientRect();

        const x = e.clientX - rect.left;
        const y = e.clientY - rect.top;

        card.style.backgroundPosition = `${x}px ${y}px`;

    });

});


// ======================================
// ANIMATED COUNTER
// ======================================

const counters = document.querySelectorAll(".counter");

counters.forEach(counter => {

    counter.innerText = "0";

    const updateCounter = () => {

        const target = +counter.getAttribute("data-target");

        const c = +counter.innerText;

        const increment = target / 80;

        if (c < target) {

            counter.innerText = `${Math.ceil(c + increment)}`;

            setTimeout(updateCounter, 20);

        }
        else {

            counter.innerText = target;

        }

    };

    updateCounter();

});


// ======================================
// SIDEBAR MOBILE
// ======================================

const sidebar = document.querySelector(".sidebar");
const menuBtn = document.querySelector(".menu-btn");

if (menuBtn && sidebar) {

    menuBtn.addEventListener("click", () => {

        sidebar.classList.toggle("show");

    });

}


// ======================================
// SCROLL SHADOW
// ======================================

window.addEventListener("scroll", () => {

    const topbar = document.querySelector(".topbar");

    if (!topbar) return;

    if (window.scrollY > 20) {

        topbar.style.boxShadow = "0 12px 30px rgba(0,0,0,.15)";

    }
    else {

        topbar.style.boxShadow = "0 10px 30px rgba(0,0,0,.08)";

    }

});


// ======================================
// BUTTON RIPPLE
// ======================================

document.querySelectorAll(".btn").forEach(btn => {

    btn.addEventListener("click", function (e) {

        const circle = document.createElement("span");

        const d = Math.max(this.clientWidth, this.clientHeight);

        circle.style.width = circle.style.height = d + "px";

        circle.style.left = e.offsetX - d / 2 + "px";

        circle.style.top = e.offsetY - d / 2 + "px";

        circle.classList.add("ripple");

        this.appendChild(circle);

        setTimeout(() => {

            circle.remove();

        }, 600);

    });

});


// ======================================
// TOOLTIP
// ======================================

document.querySelectorAll("[title]").forEach(el => {

    el.addEventListener("mouseenter", () => {

        el.style.cursor = "pointer";

    });

});

console.log("SmartLibrary Admin Loaded Successfully");

document.addEventListener("DOMContentLoaded", function () {

    const searchInput = document.getElementById("categorySearch");

    if (searchInput) {

        searchInput.addEventListener("keyup", function () {

            const searchValue = this.value.toLowerCase();

            const rows = document.querySelectorAll(
                ".category-table tbody tr"
            );

            rows.forEach(function (row) {

                const text = row.innerText.toLowerCase();

                if (text.includes(searchValue)) {
                    row.style.display = "";
                }
                else {
                    row.style.display = "none";
                }

            });

        });

    }

});