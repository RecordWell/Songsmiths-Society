let currentColumnCount = 1;
const stringNames = ['e', 'B', 'G', 'D', 'A', 'E'];
let lastSelectedInput = null;

document.addEventListener('DOMContentLoaded', () => {
    createTabGrid();
    initCopyButton();
}); // Ensures the grid is built and the copy button is ready as soon as the page loads

//String means row
function createNewCell(s, c) {
    let input = document.createElement('input'); 
    input.type = "text"; // Set the input type to text, allowing users to enter fret numbers and keys
    input.className = "tab-cell"; // Add a class for styling, see site.css for reference
    input.dataset.string = s; // Store the string index in a data attribute
    input.dataset.column = c; // Store the column index in a data attribute
    input.maxLength = 12; // Set the maximum length of the input to 12 characters
    input.onfocus = () => { lastSelectedInput = input; }; // Update the last selected input when this input gains focus
    input.oninput = updateJson; // Call the updateJson function whenever the input value changes

    input.onkeydown = (e) => {
        const s = parseInt(input.dataset.string); // Parse the string index from the data attribute, which tells us which string this cell belongs to
        const c = parseInt(input.dataset.column); // Parse the column index from the data attribute, which tells us which column this cell belongs to
        let target;

        if (e.key === "ArrowRight") target = document.querySelector(`[data-string="${s}"][data-column="${c + 1}"]`); 
        if (e.key === "ArrowLeft") target = document.querySelector(`[data-string="${s}"][data-column="${c - 1}"]`);
        if (e.key === "ArrowUp") target = document.querySelector(`[data-string="${s - 1}"][data-column="${c}"]`);
        if (e.key === "ArrowDown") target = document.querySelector(`[data-string="${s + 1}"][data-column="${c}"]`);
        if (e.key.toLowerCase() === "m") {
            e.preventDefault(); // prevent the default "m" character from being entered into the input
            togglePalmMute();
        } // We check for "m" key to toggle Palmmuting

        // add beat
        if (e.key === "+") {
            e.preventDefault(); // Prevent the default behavior of adding a "+" character to the input
            addColumn();
            // move focus to the newly created column
            setTimeout(() => {
                const newFocus = document.querySelector(`[data-string="${s}"][data-column="${c + 1}"]`);
                if (newFocus) newFocus.focus();
            }, 10); // We use a timeout to ensure the new column is created before we try to focus it, 10 milliseconds.
        }

        // Delete beat (Using "Delete" key)
        // We use e.key === "Delete" (the DEL key), not "Backspace" because "Backspace" is used to delete characters inside the input.
        if (e.key === "Delete") {
            e.preventDefault();
            deleteColumn();
        }

        // Add the bar line
        if (e.key === "|") {
            e.preventDefault();
            toggleBarLine();
        }

        if (target) { // If we found a valid target based on the arrow key pressed, we prevent the default behavior (which would move the cursor inside the input) and instead move the focus to the target cell. This allows for smooth navigation between cells using the arrow keys.
            e.preventDefault();
            target.focus();
        }
    };

    return input; // Return the newly created input element so it can be added to the grid.
}

// GENERATE BOTTOM TAB GRID
function createTabGrid() {
    const grid = document.getElementById('tab-grid'); //Get the container where we will build our grid, see Workshop/Guitar.cshtml for reference, site.css for style
    if (!grid) return;
    grid.innerHTML = ''; // Clear existing grid before rebuilding (important for loading new riffs or resetting)

    //For each string (6 total), we create a row with a label and the apropriate number of cells based on currentColumnCount. Each cell is an input that we can interact with.
    for (let s = 0; s < 6; s++) {
        let row = document.createElement('div'); // Create a new div for the row
        row.className = "tab-row d-flex align-items-center"; // Add classes for styling and layout (using Bootstrap's flex utilities)
        row.innerHTML = `<div class="string-label">${stringNames[s]}|</div>`; // Add the string label (e.g., "e|", "B|", etc.) at the start of the row

        for (let c = 0; c < currentColumnCount; c++) {
            row.appendChild(createNewCell(s, c)); // For each column, create a new cell and append it to the row. The createNewCell function sets up the input and its event handlers. This creates 6 cells per row, and the number of rows is determined by the number of strings (6).
        }
        grid.appendChild(row); // Finally, append the completed row to the grid container
    }
} 

function addModifier(char) {
    if (lastSelectedInput) {
        lastSelectedInput.value += char;
        updateJson();
        lastSelectedInput.focus();
    }
} // See Guitar.cshtml for reference, used on thing like -> onclick="addModifier('~')"

function addColumn() {
    const grid = document.getElementById('tab-grid');
    const rows = grid.querySelectorAll('.tab-row');

    if (rows.length === 0) return;

    // Determine where to insert
    // If we have a selected input, we find its column index
    let insertAfterIndex = -1;
    if (lastSelectedInput) {
        insertAfterIndex = parseInt(lastSelectedInput.dataset.column); // This is the column index of the currently selected cell, we will insert after this index
    }

    rows.forEach((row, stringIndex) => {
        //Create the new cell
        // We temporarily use a placeholder column index, we will fix all indices next
        const newCell = createNewCell(stringIndex, -1);

        if (insertAfterIndex !== -1) {
            // Find the cell currently at that position in this specific row
            const referenceCell = row.querySelector(`[data-column="${insertAfterIndex}"]`);
            if (referenceCell) {
                // Insert immediately after the highlighted one
                referenceCell.insertAdjacentElement('afterend', newCell);
            } else {
                row.appendChild(newCell);
            }
        } else {
            // If there is no selection? Just add to the end
            row.appendChild(newCell);
        }
    });

    // Recalculate all column indices
    // Because we inserted in the middle, "Column 5" might now be "Column 6"
    reIndexColumns();

    currentColumnCount++;
    updateJson();
}

function toggleBarLine() {
    if (!lastSelectedInput) {
        showToast("Select a beat first to place the bar line.", "danger");
        return;
    }

    const colIndex = lastSelectedInput.dataset.column;
    const allCellsInCol = document.querySelectorAll(`[data-column="${colIndex}"]`);

    // Check if the first cell already has the bar
    const hasBar = allCellsInCol[0].classList.contains('bar-line');

    allCellsInCol.forEach(cell => {
        if (hasBar) {
            cell.classList.remove('bar-line');
        } else {
            cell.classList.add('bar-line');
        }
    });

    // Save this state into your JSON so the database knows which beats are bars
    updateJson();
} // This function toggles the "bar-line" class on all cells in the selected column.

function deleteColumn() {
    if (!lastSelectedInput) {
        showToast("Please click on a beat first to select which one to delete.", "danger");
        return;
    }

    // Remember where we are
    const stringIndex = lastSelectedInput.dataset.string;
    const colToDelete = parseInt(lastSelectedInput.dataset.column);

    // ffind the beat to the left (if it exists)
    const targetCol = colToDelete > 0 ? colToDelete - 1 : 0;
    const previousBeat = document.querySelector(`[data-string="${stringIndex}"][data-column="${targetCol}"]`);

    // Find all cells in the column to be deleted and remove them
    const allCellsAtCol = document.querySelectorAll(`[data-column="${colToDelete}"]`);
    allCellsAtCol.forEach(cell => cell.remove());

    // Recalculate indices so the data stays 0, 1, 2, 3...
    reIndexColumns();
    currentColumnCount--;

    // Move the highlight/focus
    if (previousBeat) {
        previousBeat.focus();
        lastSelectedInput = previousBeat;
    } else {
        lastSelectedInput = null;
    }

    updateJson();
    //console.log(`Deleted column ${colToDelete}. Selection moved to ${targetCol}.`);
}


function reIndexColumns() {
    const rows = document.querySelectorAll('.tab-row');
    rows.forEach(row => {
        const cells = row.querySelectorAll('.tab-cell');
        cells.forEach((cell, newIndex) => {
            cell.dataset.column = newIndex;
        });
    });
}// Helper to keep the data-column attributes in sync with the visual order

function updateJson() {
    const data = Array.from(document.querySelectorAll('.tab-cell'))
        .filter(c => c.value.trim() !== "" || c.classList.contains('bar-line')) // Keep it if it has a note OR a bar
        .map(c => ({
            s: parseInt(c.dataset.string), // String index (0-5) where high e = 0 and low E = 5
            c: parseInt(c.dataset.column), // Column index (0, 1, 2, etc.) representing the beat position in the riff
            f: c.value, // Beat value (e.g., "3", "5h7", "x", etc.) entered by the user.
            b: c.classList.contains('bar-line'),
            p: c.classList.contains('palm-mute')
        })); // This creates an array of objects representing the non-empty cells in the grid, including their string index (s), column index (c), fret value (f), and whether they have a bar line (b) or palm mute (p). This structured data can then be easily saved or exported as JSON.

    document.getElementById('tabDataInput').value = JSON.stringify(data); // convert data to string
}

async function saveRiff() { 
    // Sync grid to data
    updateJson();
    const data = document.getElementById('tabDataInput').value;

    if (!data || data === "[]") {
        showToast("Tab is empty!", "danger");
        return;
    } // deny saving empty tabs

    // Check if the browser supports the File System Access API
    if ('showSaveFilePicker' in window) {
        try {
            // Open the "Save As" dialog
            const handle = await window.showSaveFilePicker({
                suggestedName: 'riff.json',
                types: [{
                    description: 'JSON File',
                    accept: { 'application/json': ['.json'] },
                }],
            });

            // Create a writable stream and save the data
            const writable = await handle.createWritable();
            await writable.write(data);
            await writable.close();

            //console.log("File saved successfully!");
        } catch (err) {
            // User cancelled the dialog or an error occurred
            if (err.name !== 'AbortError') {
                console.error("Save failed:", err);
            }
        }
    } else {
        // Fallback for older browsers (like Firefox or older Safari)
        // This will still download automatically
        const blob = new Blob([data], { type: "application/json" });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url; 

        // Prompt for filename using a simple prompt if the API isn't supported
        const fileName = prompt("Enter filename:", "my-riff.json") || "my-riff.json";
        a.download = fileName.endsWith('.json') ? fileName : fileName + '.json';

        document.body.appendChild(a);
        a.click();
        document.body.removeChild(a);
        URL.revokeObjectURL(url); // Clean up the virtual URL reference from browser memory
    }
}

// Load riff
function handleFileSelect(event) {
    if (currentColumnCount > 1 && !confirm("Loading a file will overwrite your current progress. Continue?")) {
        event.target.value = ""; 
        return;
    }

    const file = event.target.files[0];
    if (!file) return;

    // Initialize FileReader to read the local file asset asynchronously    
    const reader = new FileReader();

    // Event fires automatically once the browser finishes reading the file contents
    reader.onload = function (e) {
        const content = e.target.result;
        loadRiff(content); // Pass the text content to your existing loadRiff logic
    };
    // Start off the read operation targeting raw plain text/JSON data
    reader.readAsText(file);
}

function loadRiff(jsonData) {
    if (!jsonData) return;

    try {
        const tabData = JSON.parse(jsonData);

        // Find max column to rebuild grid
        const maxCol = tabData.reduce((max, item) => Math.max(max, item.c), 0);
        currentColumnCount = maxCol + 1;

        createTabGrid(); // Clears and builds new rows

        // Fill the data
        tabData.forEach(item => {
            const cell = document.querySelector(`[data-string="${item.s}"][data-column="${item.c}"]`);
            if (cell) {
                cell.value = item.f || "";

                // Re-apply Bar Lines
                if (item.b) {
                    const allCellsInCol = document.querySelectorAll(`[data-column="${item.c}"]`);
                    allCellsInCol.forEach(c => c.classList.add('bar-line'));
                }

                // Re-apply Palm Muting
                if (item.p) {
                    const allCellsInCol = document.querySelectorAll(`[data-column="${item.c}"]`);
                    allCellsInCol.forEach(c => c.classList.add('palm-mute'));
                }
            }
        });

        // Update ASCII output
        exportToASCII();

        /* console.log("Riff loaded successfully."); */
    } catch (err) {
        showToast("Invalid JSON file.", "danger");
        console.error(err);
    }
}

function exportToASCII() {
    const strings = ['e', 'B', 'G', 'D', 'A', 'E'];
    const totalCols = currentColumnCount;
    let hasMutes = false;

    //Ruler (Find max width of each column)
    let colWidths = [];
    for (let c = 0; c < totalCols; c++) {
        let maxWidth = 1;
        for (let s = 0; s < 6; s++) {
            const val = document.querySelector(`[data-string="${s}"][data-column="${c}"]`).value.trim();
            if (val.length > maxWidth) maxWidth = val.length;
        }
        colWidths[c] = maxWidth;
    }

    //Build the Palm Mute line (TOP)
    let pmLine = "   "; // Aligns with e|-, 3 chars
    let currentMuteGroup = [];

    for (let c = 0; c < totalCols; c++) {
        const cell = document.querySelector(`[data-column="${c}"]`); //
        const isMuted = cell.classList.contains('palm-mute');
        const isBar = cell.classList.contains('bar-line');
        const nextMuted = (c < totalCols - 1) ? document.querySelector(`[data-column="${c + 1}"]`).classList.contains('palm-mute') : false;

        let w = colWidths[c] + 1;

        if (isMuted) {
            hasMutes = true;
            currentMuteGroup.push(w);

            // STOP the bracket if Next isn't muted OR Current column is a Bar Line
            if (!nextMuted || isBar) {
                let totalGroupWidth = currentMuteGroup.reduce((a, b) => a + b, 0);
                let activeWidth = totalGroupWidth - 1;
                let groupString = "";

                if (activeWidth < 2) {
                    groupString = "p "; // it shows "P" if there's only 1 character
                } else if (activeWidth < 8) {
                    groupString = "|" + "-".repeat(activeWidth - 2) + "| "; // It shows |-| if there's 2 to 7 characters
                } else {
                    groupString = "|-P.M." + "-".repeat(activeWidth - 7) + "| "; // It shows |-P.M.-| if there are more than 7 characters
                }

                pmLine += groupString;
                currentMuteGroup = []; // Reset
            }
        } else {
            pmLine += " ".repeat(w); // Append the completed bracket text block into our main palm mute string row
        }

        // If it's a bar line, add the 2 spaces and ensure the group is reset
        if (isBar) {
            pmLine += "  ";
            currentMuteGroup = [];
        }

    }

    // Build the Strings
    let tabBody = "";
    for (let s = 0; s < 6; s++) {
        let line = `${strings[s]}|-`;
        for (let c = 0; c < totalCols; c++) {
            const cell = document.querySelector(`[data-string="${s}"][data-column="${c}"]`);
            let val = cell.value.trim();
            line += val.padEnd(colWidths[c], "-") + "-";
            if (cell.classList.contains('bar-line')) line += "|-";
        }
        tabBody += line + "\n";
    }// loop that builds the text rows sequentially from the 1st string down to the 6th string

    document.getElementById('asciiOutput').innerText = (hasMutes ? pmLine + "\n" : "") + tabBody; // Combine the assets together, stripping out the top PM row if no mutes were found, and push it directly to the UI

    showToast("ASCII Tab generated!", "info");
}

function initCopyButton() {
    const btn = document.getElementById('copyBtn');
    if (btn) {
        btn.addEventListener('click', function (e) {
            const copyText = document.getElementById("asciiOutput");

            if (!copyText) {
                console.error("Could not find asciiOutput textarea"); // Should never hit
                return;
            }

            navigator.clipboard.writeText(copyText.innerText).then(() => {
                // Use currentTarget to ensure we always get the <button> element
                const button = e.currentTarget;

                if (button) {
                    const original = button.innerHTML;
                    button.innerHTML = "Copied!";
                    setTimeout(() => {
                        button.innerHTML = original;
                    }, 2000); // The button changes for 2 seconds before reverting back to its original state
                }
            }).catch(err => {
                console.error("Clipboard Error: ", err);
            });
            showToast("Copied!", "info");
        });
    }
}

function togglePalmMute() {
    if (!lastSelectedInput) {
        showToast("Select a beat to toggle Palm Muting.", "danger");
        return;
    }

    const colIndex = lastSelectedInput.dataset.column;
    const allCellsInCol = document.querySelectorAll(`[data-column="${colIndex}"]`);

    // Check if it's already muted
    const isMuted = allCellsInCol[0].classList.contains('palm-mute');

    allCellsInCol.forEach(cell => {
        if (isMuted) {
            cell.classList.remove('palm-mute');
        } else {
            cell.classList.add('palm-mute');
        }
    });

    updateJson();
}