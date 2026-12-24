(() => {
    const refreshContainer = (url, selector) => {
        $.get(url)
            .done(data => $(selector).html(data))
            .fail((xhr, status, error) => console.error(`Unable to refresh ${selector}: ${status} ${error}`));
    };

    const refreshAnnouncements = () => refreshContainer("/Dashboard/GetAnnouncements", "#announcements-container");
    const refreshUpdates = () => refreshContainer("/Dashboard/GetUpdates", "#updates-container");
    const refreshLeaderboard = () => refreshContainer("/Dashboard/GetLeaderboard", "#leaderboard-container");

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/SportsHub")
        .withAutomaticReconnect()
        .build();

    connection.on("ReceiveAnnouncement", refreshAnnouncements);
    connection.on("ReceiveUpdate", refreshUpdates);
    connection.on("ReceiveResult", () => {
        refreshLeaderboard();
        refreshUpdates();
    });

    connection.start().catch(error => console.error("SignalR connection error:", error.toString()));

    window.setInterval(() => {
        refreshAnnouncements();
        refreshUpdates();
        refreshLeaderboard();
    }, 120000);
})();
