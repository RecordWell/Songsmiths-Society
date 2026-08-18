document.addEventListener("DOMContentLoaded", () => {
    const chatBox = document.getElementById("chat-box");
    const userInput = document.getElementById("user-input"); 
    const sendBtn = document.getElementById("send-btn");

    const userDisplayNameElement = document.getElementById("user-display-name"); // input hidden in Chatbot.cshtml
    const userDisplayName = userDisplayNameElement ? userDisplayNameElement.value : "You";

    scrollToBottom();

    sendBtn.addEventListener("click", sendMessage);

    userInput.addEventListener("keypress", (e) => {
        if (e.key === "Enter") {
            sendMessage();
        }
    });

    async function sendMessage() {
        const text = userInput.value.trim();
        if (!text) return;

        // Append user's message bubble
        appendMessage(true, text);
        userInput.value = "";

        // Append a temporary "Thinking..." bubble (returns a unique 'ai-...' ID)
        //const thinkingId = appendMessage(false, "AI is typing..."); <- REPLACED
        const thinkingId = appendMessage(false, '<div class="typing-loader"><span></span><span></span><span></span></div>');
        scrollToBottom();

        userInput.disabled = true;
        sendBtn.disabled = true;
        //
        try {
            // send an async POST request to the server, targeting the 'SendMessage'. See OnPostSendMessageAsync in Chatbot.cshtml.cs
            const response = await fetch("?handler=SendMessage", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                    "RequestVerificationToken": document.querySelector('input[name="__RequestVerificationToken"]')?.value || "" // Locate the antiforgery token in the HTML DOM and send it along to pass security validation, see @Html.AntiForgeryToken() in Chatbot.cshtml.
                },
                body: JSON.stringify({ message: text })
            });

            if (response.ok) {
                const data = await response.json();
                // This now targets the "ai-" specific ID perfectly!
                document.getElementById(thinkingId).innerText = data.reply;
            } else {
                document.getElementById(thinkingId).innerText = "Error: Could not process request.";
            }
        } catch (error) {
            document.getElementById(thinkingId).innerText = "Error connecting to server.";
        }
        userInput.disabled = false;
        sendBtn.disabled = false;
        userInput.focus();
        scrollToBottom();
    }

    function appendMessage(isUser, messageText) {
        const prefix = isUser ? "user-" : "ai-"; // Set a prefix string based on who sent the message: "user-" or "ai-"
        // Adding performance.now() or a random number ensures absolute uniqueness if called instantly
        const uniqueId = prefix + Date.now() + "-" + Math.floor(Math.random() * 1000); // Now create an absolute unique ID by combining the prefix, current timestamp, and a random number (0-999)

        const msgDiv = document.createElement("div");

        if (isUser) {
            msgDiv.className = "align-self-end bg-primary rounded px-3 py-2 my-1";
            msgDiv.style.maxWidth = "75%";
            msgDiv.innerHTML = `<h6 class="d-block text-light text-end">${userDisplayName}</h6><span id="${uniqueId}"></span>`;
        } else {
            msgDiv.className = "align-self-start bg-secondary rounded px-3 py-2 my-1";
            msgDiv.style.maxWidth = "75%";
            msgDiv.innerHTML = `<h6 class="d-block text-warning">AI</h6><span id="${uniqueId}" style="white-space: pre-wrap;"></span>`;
        } // This builds the <div> message.

        chatBox.appendChild(msgDiv); // Graphically attaches the new configured message <div> element to the end of the chat box container.

        // Check if it is a user message to handle text insertion securely
        if (isUser) {
            document.getElementById(uniqueId).innerText = messageText; // Safe text for user (Innertext)
        } else {
            document.getElementById(uniqueId).innerHTML = messageText; // Allows the animation HTML for AI (InnterHTML)
        }

        // Return the generated unique ID string back to the function caller so they can target this specific bubble later
        return uniqueId;
    }

    //shift the view to the very bottom
    function scrollToBottom() {
        chatBox.scrollTop = chatBox.scrollHeight;
    }
});