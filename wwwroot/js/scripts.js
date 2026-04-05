const connection = new signalR.HubConnectionBuilder()
    .withUrl("/scoreHub")
    .withAutomaticReconnect()
    .build();

connection.onreconnecting(() => {
    document.getElementById("connectionStatus").textContent = "Reconnecting...";
    document.getElementById("connectionStatus").style.color = "#aaa";
});

connection.onreconnected(() => {
    document.getElementById("connectionStatus").textContent = "● Live";
    document.getElementById("connectionStatus").style.color = "#22c55e";
});

function switchTab(tab) {
    document.querySelectorAll(".tab-btn").forEach(b => b.classList.remove("active"));
    document.querySelectorAll(".tab-content").forEach(c => c.classList.remove("active"));
    document.getElementById("tab-" + tab).classList.add("active");
    event.target.classList.add("active");
}

function formatDateTime(dtGMT) {
    if (!dtGMT) return "";
    const dt = new Date(dtGMT + "Z");
    return dt.toLocaleString("en-IN", {
        timeZone: "Asia/Kolkata",
        day: "numeric", month: "short",
        hour: "2-digit", minute: "2-digit"
    }) + " IST";
}

function extractCRR(status) {
    const match = status?.match(/CRR[:\s]*([\d.]+)/i);
    return match ? match[1] : null;
}

function renderLive(m) {
    if (!m) return `<p class="no-data">No live match right now.</p>`;

    const score0 = m.score?.[0] ? `${m.score[0].r}/${m.score[0].w}` : "Loading";
    const overs0 = m.score?.[0] ? `${m.score[0].o} ov` : "";
    const score1 = m.score?.[1] ? `${m.score[1].r}/${m.score[1].w}` : "Yet to bat";
    const overs1 = m.score?.[1] ? `${m.score[1].o} ov` : "";
    const crr = extractCRR(m.status);
    const team0 = m.teams?.[0] ?? "Team 1";
    const team1 = m.teams?.[1] ?? "Team 2";

    return `
        <div class="live-card">
            <span class="live-badge">● LIVE</span>
            <div class="match-title">${m.name}</div>
            <div class="teams-row">
                <div class="team-block">
                    <div class="team-name">${team0}</div>
                    <div class="team-score">${score0}</div>
                    <div class="team-overs">${overs0}</div>
                </div>
                <div class="vs-text">vs</div>
                <div class="team-block right">
                    <div class="team-name">${team1}</div>
                    <div class="team-score">${score1}</div>
                    <div class="team-overs">${overs1}</div>
                </div>
            </div>
            <div class="match-status">
                ${m.status}
                ${crr ? `<span class="crr-badge">CRR ${crr}</span>` : ""}
            </div>
        </div>`;
}

function renderResults(results) {
    if (!results || results.length === 0)
        return `<p class="no-data">No recent results.</p>`;

    return results.map(m => {
        const score0 = m.score?.[0] ? `${m.score[0].r}/${m.score[0].w} (${m.score[0].o})` : "—";
        const score1 = m.score?.[1] ? `${m.score[1].r}/${m.score[1].w} (${m.score[1].o})` : "—";
        const team0 = m.teams?.[0] ?? "Team 1";
        const team1 = m.teams?.[1] ?? "Team 2";
        return `
            <div class="result-card">
                <div class="result-teams">
                    <div>
                        <div class="result-team">${team0}</div>
                        <div class="result-score">${score0}</div>
                    </div>
                    <div style="color:#333; padding:0 12px;">vs</div>
                    <div style="text-align:right">
                        <div class="result-team">${team1}</div>
                        <div class="result-score">${score1}</div>
                    </div>
                </div>
                <div class="result-status">${m.status}</div>
                <div class="result-venue">${m.venue}</div>
            </div>`;
    }).join("");
}

function renderUpcoming(upcoming) {
    if (!upcoming || upcoming.length === 0)
        return `<p class="no-data">No upcoming matches.</p>`;

    return upcoming.map(m => {
        const team0 = m.teams?.[0] ?? "TBC";
        const team1 = m.teams?.[1] ?? "TBC";
        return `
            <div class="upcoming-card">
                <div>
                    <div class="upcoming-teams">${team0} vs ${team1}</div>
                    <div class="upcoming-meta">${m.venue}</div>
                </div>
                <div class="upcoming-time">${formatDateTime(m.dateTimeGMT)}</div>
            </div>`;
    }).join("");
}

connection.on("ReceiveScore", function (data) {
    console.log("ReceiveScore fired!", data);
    if (!data) return;

    document.getElementById("tab-live").innerHTML = renderLive(data.liveMatch);
    document.getElementById("tab-results").innerHTML = renderResults(data.recentResults);
    document.getElementById("tab-upcoming").innerHTML = renderUpcoming(data.upcomingMatches);
});

connection.start()
    .then(() => {
        console.log("SignalR connected");
        document.getElementById("connectionStatus").textContent = "● Live";
        document.getElementById("connectionStatus").style.color = "#22c55e";

        setTimeout(() => {
            connection.invoke("RequestData")
                .catch(err => console.error("RequestData error:", err));
        }, 1000);
    })
    .catch(err => console.error("SignalR error:", err));