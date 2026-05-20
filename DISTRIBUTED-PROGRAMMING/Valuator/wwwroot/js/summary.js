(function () {
    const root = document.getElementById("summaryState");
    if (!root) {
        return;
    }

    const textId = root.dataset.textId;
    const statusUrl = root.dataset.statusUrl;
    const rankNode = document.getElementById("rankValue");
    const similarityNode = document.getElementById("similarityValue");

    if (!textId || !statusUrl || !rankNode || !similarityNode) {
        return;
    }

    let pollTimer = null;

    const stopPolling = function () {
        if (pollTimer) {
            clearInterval(pollTimer);
            pollTimer = null;
        }
    };

    const updateView = function (status) {
        if (status.rankReady) {
            rankNode.textContent = "Rank: " + status.rank;
            rankNode.dataset.ready = "true";
            stopPolling();
        } else {
            rankNode.textContent = "Ожидается оценка ранга";
            rankNode.dataset.ready = "false";
        }

        similarityNode.textContent = "Плагиат: " + status.similarity;
    };

    const loadStatus = async function () {
        try {
            const separator = statusUrl.indexOf("?") >= 0 ? "&" : "?";
            const response = await fetch(statusUrl + separator + "id=" + encodeURIComponent(textId), {
                credentials: "same-origin"
            });
            if (!response.ok) {
                return;
            }

            const status = await response.json();
            updateView(status);
        } catch {

        }
    };

    if (rankNode.dataset.ready !== "true") {
        pollTimer = setInterval(loadStatus, 1000);
        loadStatus();

        if (window.signalR) {
            const connection = new signalR.HubConnectionBuilder()
                .withUrl("/hubs/summary", { withCredentials: true })
                .withAutomaticReconnect()
                .build();

            connection.on("RankCalculated", async function (payload) {
                if (!payload || payload.textId !== textId) {
                    return;
                }

                await loadStatus();
            });

            connection.start()
                .then(loadStatus)
                .catch(function () { });
        }
    }
})();
