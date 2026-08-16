// FlowersOnline storefront interactions
(function () {
    "use strict";

    // --- Toast notifications ---
    function toast(message) {
        let el = document.querySelector(".toast-note");
        if (!el) {
            el = document.createElement("div");
            el.className = "toast-note";
            document.body.appendChild(el);
        }
        el.textContent = message;
        el.classList.add("show");
        clearTimeout(el._timer);
        el._timer = setTimeout(() => el.classList.remove("show"), 2500);
    }

    // --- Update the cart badge count in the header ---
    function updateCartBadge(count) {
        document.querySelectorAll("[data-cart-count]").forEach((badge) => {
            badge.textContent = count;
            badge.style.display = count > 0 ? "" : "none";
        });
    }

    // --- Quantity steppers (product details page) ---
    document.addEventListener("click", function (e) {
        const minus = e.target.closest("[data-qty-minus]");
        const plus = e.target.closest("[data-qty-plus]");
        if (minus || plus) {
            const wrap = e.target.closest(".qty-control");
            const input = wrap ? wrap.querySelector("input") : null;
            if (input) {
                let val = parseInt(input.value, 10) || 1;
                val += plus ? 1 : -1;
                if (val < 1) val = 1;
                input.value = val;
            }
        }
    });

    // --- Add to cart (AJAX) ---
    document.addEventListener("click", async function (e) {
        const btn = e.target.closest("[data-add-to-cart]");
        if (!btn) return;
        e.preventDefault();

        const productId = parseInt(btn.getAttribute("data-product-id"), 10);
        let quantity = 1;
        const qtySel = btn.getAttribute("data-qty-source");
        if (qtySel) {
            const qtyEl = document.querySelector(qtySel);
            if (qtyEl) quantity = parseInt(qtyEl.value, 10) || 1;
        }

        btn.disabled = true;
        const original = btn.textContent;
        btn.textContent = "Adding…";

        try {
            const res = await fetch("/api/cart/add", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ productId, quantity })
            });
            if (!res.ok) throw new Error("Failed");
            const cart = await res.json();
            updateCartBadge(cart.totalQuantity);
            toast("Added to cart ✓");
            btn.textContent = "Added ✓";
        } catch (err) {
            toast("Sorry, could not add to cart.");
            btn.textContent = original;
        } finally {
            setTimeout(() => {
                btn.disabled = false;
                btn.textContent = original;
            }, 1200);
        }
    });
})();
