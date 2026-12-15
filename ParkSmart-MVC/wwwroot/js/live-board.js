// Live updates for the garage map and the display board.
// Page requirements: an element with data-live-garage="<garageId>", tiles with data-slot-id,
// counters with data-count="available|reserved|occupied|outofservice",
// optional data-floor-free="<floorNumber>" and data-live-state.
(function () {
    const root = document.querySelector("[data-live-garage]");
    if (!root || typeof signalR === "undefined") return;

    const garageId = parseInt(root.dataset.liveGarage, 10);
    const stateEl = document.querySelector("[data-live-state]");
    const statuses = ["available", "reserved", "occupied", "outofservice"];
    const labels = { Available: "Available", Reserved: "Reserved", Occupied: "Occupied", OutOfService: "Out of service" };

    function setState(text) { if (stateEl) stateEl.textContent = text; }

    function updateTile(slotId, status) {
        document.querySelectorAll('[data-slot-id="' + slotId + '"]').forEach(function (el) {
            statuses.forEach(function (c) { el.classList.remove(c); });
            el.classList.add(status.toLowerCase());
            const label = el.querySelector("[data-label]");
            if (label) label.textContent = labels[status] || status;
        });
        document.dispatchEvent(new CustomEvent("slot-updated", { detail: { slotId: slotId, status: status } }));
    }

    function updateCounters(s) {
        const values = { available: s.available, reserved: s.reserved, occupied: s.occupied, outofservice: s.outOfService };
        Object.keys(values).forEach(function (key) {
            document.querySelectorAll('[data-count="' + key + '"]').forEach(function (el) { el.textContent = values[key]; });
        });
        (s.floors || []).forEach(function (f) {
            document.querySelectorAll('[data-floor-free="' + f.floorNumber + '"]').forEach(function (el) { el.textContent = f.available; });
        });
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/parkingHub")
        .withAutomaticReconnect()
        .build();

    connection.on("SlotStatusChanged", function (d) { updateTile(d.slotId, d.status); });
    connection.on("CountersUpdated", updateCounters);

    connection.onreconnecting(function () { setState("Reconnecting"); });
    connection.onreconnected(function () {
        connection.invoke("JoinGarage", garageId);
        setState("Live");
    });
    connection.onclose(function () { setState("Offline"); });

    connection.start()
        .then(function () { return connection.invoke("JoinGarage", garageId); })
        .then(function () { setState("Live"); })
        .catch(function () { setState("Offline"); });
})();
