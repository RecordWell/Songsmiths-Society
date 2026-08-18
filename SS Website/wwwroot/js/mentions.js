document.addEventListener("DOMContentLoaded", () => {

    // Global trackers to know exactly which field we are working with
    let activeTextarea = null;
    let activeDropdown = null;

    //   Listen globally to any typing on the page
    document.addEventListener("keyup", async (e) => {
        // Only run if the user is typing inside a mentionenabled textarea
        if (!e.target.classList.contains("mention-input")) return;

        activeTextarea = e.target;

        // Find the specific dropdown matching this textarea's parent container group
        const container = activeTextarea.closest(".target-mention-container");
        activeDropdown = container ? container.querySelector(".mention-dropdown") : null;

        if (!activeTextarea || !activeDropdown) return;

        const pos = activeTextarea.selectionStart;
        const text = activeTextarea.value.substring(0, pos);

        // Detect @username prefix
        const match = text.match(/\u0040([A-Za-z0-9_]*)$/);

        if (match) {
            const query = match[1];
            await showMentionDropdown(query);
        } else {
            hideMentionDropdown();
        }
    });

    // Close dropdowns if the user clicks somewhere else on the page
    document.addEventListener("click", (e) => {
        if (activeDropdown && !e.target.closest(".target-mention-container")) {
            hideMentionDropdown();
        }
    });

    async function showMentionDropdown(query) {
        if (!query) {
            hideMentionDropdown();
            return;
        } // If there is nothing to search for, stop immediately.

        // Fetch users using the current page's route handler endpoint
        const response = await fetch(`/api/users/search?query=${query}`);
        const users = await response.json();

        if (!users || users.length === 0) {
            hideMentionDropdown();
            return;
        }// If not in the database then stop 

        activeDropdown.innerHTML = "";

        users.forEach(u => {
            const item = document.createElement("div");
            item.classList.add("dropdown-item");
            item.style.cursor = "pointer";
            item.textContent = u.displayName; // Loops through every matching user returned from the server. It creates a brand-new clickable item (div) for each person and sets their name as the text.

            // Use mousedown instead of click to prevent losing textarea focus prematurely
            item.onmousedown = (event) => {
                event.preventDefault();
                insertMention(u.userName);
            };

            activeDropdown.appendChild(item);
        });

        activeDropdown.style.display = "block"; // for visibility
    }

    function hideMentionDropdown() {
        if (activeDropdown) {
            activeDropdown.style.display = "none";
        }
    }// Simply changes the CSS style of the dropdown to none so it vanishes from the user's view.

    function insertMention(username) {
        if (!activeTextarea) return;

        const pos = activeTextarea.selectionStart;
        const text = activeTextarea.value; // "Hello, it's @cy here"

        // .substring = "Hello it's @cy "
        // .replace = "Hello it's @cyr "
        // therefore before becomes "Hello it's @cyr "
        const before = text.substring(0, pos)
            .replace(/\u0040([A-Za-z0-9_]*)$/, "@" + username + " ");

        // Cut out everything that was sitting to the right of the cursor   
        // after = "here"
        const after = text.substring(pos);

        activeTextarea.value = before + after; // "Hello, it's @cyr here"

        // Return focus to the exact input box we were modifying
        activeTextarea.focus();

        // Calculate new cursor placement right after the inserted text/space
        const newCursorPos = before.length;
        activeTextarea.setSelectionRange(newCursorPos, newCursorPos);

        hideMentionDropdown();
    }
});