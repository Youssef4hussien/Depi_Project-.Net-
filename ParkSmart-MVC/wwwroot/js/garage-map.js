// Live updates for the garage map (driver side).
// It does nothing until the SignalR client library is on the page and the
// hub (/parkingHub) exists, so the map still works as a normal page before that.
(function () {
    const root = document.getElementById("garage-map");
    if (!root || typeof signalR === "undefined") return;

    const garageId = parseInt(root.dataset.garageId, 10);
    const labels = {
        available: "Available",
        reserved: "Reserved",
        occupied: "Occupied",
        outofservice: "Out of service"
    };

    function updateCounts() {
        Object.keys(labels).forEach(function (key) {
            const out = document.getElementById("count-" + key);
            if (out) out.textContent = root.querySelectorAll(".ps-spot." + key).length;
        });
    }

    function applyStatus(slotId, status) {
        const tile = document.getElementById("slot-" + slotId);
        if (!tile) return; // spot is hidden by the type filter

        const key = String(status).toLowerCase();
        tile.className = "ps-spot " + key;
        tile.dataset.status = status;

        const label = tile.querySelector(".ps-spot-label");
        if (label) label.textContent = labels[key] || status;

        updateCounts();
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/parkingHub")
        .withAutomaticReconnect()
        .build();

    connection.on("SlotStatusChanged", function (data) {
        applyStatus(data.slotId, data.status);
    });

    // After a reconnect we may have missed updates, so reload the current state.
    connection.onreconnected(function () {
        location.reload();
    });

    connection.start()
        .then(function () { return connection.invoke("JoinGarage", garageId); })
        .catch(function (err) { console.error("SignalR connection failed:", err); });
})();
