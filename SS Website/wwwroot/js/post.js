function quoteReply(userName, content) {
    const textarea = document.getElementById('ReplyContent'); // see Post.cshtml and Post.cshtml.cs for refernces

    content = content.replace(/\\n/g, '\n'); // Find every "\n" and replace them with REAL line break

    const cleanContent = content
        .split('\n')
        .filter(line => !line.trim().startsWith('>'))
        .join('\n')
        .trim(); // This erases everything in a post that starts with ">" to avoid stacking

    if (!cleanContent) {
        return; // Abort if the message being quoted is completely empty after stripping quotes
    }

    const quote = `> **@${userName} wrote:**\n> ${cleanContent.replace(/\n/g, '\n> ')}\n\n`; // Fresh quote without the previous quote

    textarea.value += quote;
    textarea.focus();
}
//reportbutton clicker
document.addEventListener("click", function (e) {
    if (e.target.closest(".report-btn")) {
        const id = e.target.closest(".report-btn").dataset.replyId;
        const topicId = document.getElementById("post-data").dataset.topicId;
        document.querySelector("#reportModal input[name='ReplyId']").value = id;
        document.querySelector("#reportModal input[name='TopicId']").value = topicId;

    }
});

// async js xml AJAX voting
async function voteTopic(type) {
    // Gather anti-forgery security token values and metadata keys to pass backend validation rules
    const token = document.querySelector('#antiforgery-form input[name="__RequestVerificationToken"]').value; //Finds a hidden security password(token) on the webpage and saves it.The server requires this password to prove the request is safe and coming from a real user.
    const topicId = document.getElementById("post-data").dataset.topicId; //Looks at the webpage data to find and save the ID number of the specific forum topic you are looking at.

    // Dispatch background POST request directly to the page model matching handler (e.g., ?handler=Like or ?handler=Dislike)
    const response = await fetch(`?handler=${type}&id=${topicId}`, { 
        method: "POST",
        headers: {
            "X-Requested-With": "XMLHttpRequest",
            "RequestVerificationToken": token //Extra information attached to the message.It includes a note saying this is a background request(XMLHttpRequest) and passes along that security password(token) we grabbed so the server approves the request.
        }
    }); // sends a background message from your browser to the website's server and waits for a reply.

    const result = await response.json();

    // Update score
    document.getElementById("topic-score").textContent = result.score;

    // Update score color
    const scoreElement = document.getElementById("topic-score");
    if (result.score > 0) {
        scoreElement.style.color = "lime";
    } else if (result.score < 0) {
        scoreElement.style.color = "red";
    } else {
        scoreElement.style.color = "inherit"; // Default: grey
    }

    // Update button colors
    document.getElementById("topic-like-btn").className =
        "btn btn-sm border-0 ms-3 me-2 " + (result.userVote === 1 ? "btn-success" : "btn-secondary");

    document.getElementById("topic-dislike-btn").className =
        "btn btn-sm border-0 me-3 " + (result.userVote === -1 ? "btn-danger" : "btn-secondary");
}

async function voteReply(type, replyId) {

    const token = document.querySelector('#antiforgery-form input[name="__RequestVerificationToken"]').value;
    const topicId = document.getElementById("post-data").dataset.topicId;

    const response = await fetch(`?handler=${type}&replyId=${replyId}&id=${topicId}`, {
        method: "POST",
        headers: {
            "X-Requested-With": "XMLHttpRequest",
            "RequestVerificationToken": token
        }
    });

    const result = await response.json();

    const scoreEl = document.getElementById(`reply-score-${replyId}`);
    scoreEl.textContent = result.score;

    if (result.score > 0) scoreEl.style.color = "lime";
    else if (result.score < 0) scoreEl.style.color = "red";
    else scoreEl.style.color = "inherit";

    document.getElementById(`reply-like-${replyId}`).className =
        "btn btn-sm border-0 me-2 " + (result.userVote === 1 ? "btn-success" : "btn-secondary");

    document.getElementById(`reply-dislike-${replyId}`).className =
        "btn btn-sm border-0 ms-2 " + (result.userVote === -1 ? "btn-danger" : "btn-secondary");
} // Same, but for Replies