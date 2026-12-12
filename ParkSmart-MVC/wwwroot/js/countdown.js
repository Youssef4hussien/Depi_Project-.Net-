// Countdown for every element with data-countdown and data-expires (UTC ISO date).
(function () {
    const timers = document.querySelectorAll("[data-countdown]");
    if (!timers.length) return;

    function format(ms) {
        const total = Math.max(0, Math.floor(ms / 1000));
        const m = Math.floor(total / 60);
        const s = total % 60;
        return m + ":" + String(s).padStart(2, "0");
    }

    timers.forEach(function (el) {
        const end = new Date(el.dataset.expires).getTime();
        let reloaded = false;

        function tick() {
            const diff = end - Date.now();
            if (diff <= 0) {
                el.textContent = "0:00";
                if (!reloaded) {
                    reloaded = true;
                    // Give the server a moment to expire the reservation, then refresh the page.
                    setTimeout(function () { location.reload(); }, 35000);
                }
                return;
            }
            el.textContent = format(diff);
        }

        tick();
        setInterval(tick, 1000);
    });
})();
