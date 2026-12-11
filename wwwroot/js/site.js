// =========================================================
// SMARTLIBRARY - USER FRONTEND JAVASCRIPT
// =========================================================

document.addEventListener("DOMContentLoaded", function () {

    // =========================
    // NAVBAR ACTIVE LINK
    // =========================

    const navLinks = document.querySelectorAll(".nav-menu a");

    navLinks.forEach(link => {

        link.addEventListener("click", function () {

            navLinks.forEach(item => {
                item.classList.remove("active");
            });

            this.classList.add("active");

        });

    });


    // =========================
    // NAVBAR SEARCH
    // =========================

    const searchInput = document.querySelector(".nav-search input");
    const searchButton = document.querySelector(".nav-search button");

    if (searchInput && searchButton) {

        searchButton.addEventListener("click", function () {

            const searchText = searchInput.value.trim();

            if (searchText === "") {

                searchInput.focus();

                return;
            }

            console.log("Searching for:", searchText);

        });

        searchInput.addEventListener("keydown", function (event) {

            if (event.key === "Enter") {

                searchButton.click();

            }

        });

    }


    // =========================
    // SCROLL NAVBAR EFFECT
    // =========================

    const navbar = document.querySelector(".main-navbar");

    window.addEventListener("scroll", function () {

        if (!navbar) return;

        if (window.scrollY > 30) {

            navbar.classList.add("navbar-scrolled");

        } else {

            navbar.classList.remove("navbar-scrolled");

        }

    });


    // =========================
    // NEWSLETTER
    // =========================

    const newsletter = document.querySelector(".newsletter");

    if (newsletter) {

        const emailInput = newsletter.querySelector("input");
        const subscribeButton = newsletter.querySelector("button");

        if (emailInput && subscribeButton) {

            subscribeButton.addEventListener("click", function () {

                const email = emailInput.value.trim();

                if (email === "") {

                    alert("Please enter your email address.");

                    emailInput.focus();

                    return;
                }

                if (!email.includes("@")) {

                    alert("Please enter a valid email address.");

                    emailInput.focus();

                    return;
                }

                alert("Thank you for subscribing to SmartLibrary!");

                emailInput.value = "";

            });

        }

    }


    // =========================
    // SMOOTH SCROLL
    // =========================

    document.querySelectorAll('a[href^="#"]').forEach(link => {

        link.addEventListener("click", function (event) {

            const targetId = this.getAttribute("href");

            if (!targetId || targetId === "#") {
                return;
            }

            const target = document.querySelector(targetId);

            if (target) {

                event.preventDefault();

                target.scrollIntoView({
                    behavior: "smooth",
                    block: "start"
                });

            }

        });

    });


    // =========================
    // SEARCH ENTER ANIMATION
    // =========================

    if (searchInput) {

        searchInput.addEventListener("focus", function () {

            this.parentElement.classList.add("search-focused");

        });

        searchInput.addEventListener("blur", function () {

            this.parentElement.classList.remove("search-focused");

        });

    }

});