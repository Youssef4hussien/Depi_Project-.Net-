// Countdown timers for "My reservations".
// Each element needs class "js-countdown" and data-expires = UTC ISO-8601 time from the server.
// The time left is calculated from the server's ExpiresAt, so it stays correct after a page refresh.
(function () {
    function format(ms) {
        const totalSeconds = Math.floor(ms / 1000);
        const m = Math.floor(totalSeconds / 60);
        const s = totalSeconds % 60;
        return m + ":" + String(s).padStart(2, "0");
    }

    function start(el) {
        const end = new Date(el.dataset.expires).getTime();

        function tick() {
            const diff = end - Date.now();
            if (diff <= 0) {
                clearInterval(timer);
                el.textContent = "Time is up";
                el.classList.add("text-danger");
                return;
            }
            el.textContent = format(diff);
            el.classList.toggle("text-danger", diff < 60000); // last minute in red
        }

        const timer = setInterval(tick, 1000);
        tick();
    }

    document.querySelectorAll(".js-countdown").forEach(start);
})();
