// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
document.addEventListener("DOMContentLoaded", function () {
    const reportModal = document.getElementById('reportModal');

    // Safely steps over pages that don't use reporting (like your index now!)
    if (reportModal) {
        // Listen for when a report modal opens and inject data attributes dynamically
        reportModal.addEventListener('show.bs.modal', function (event) {
            const button = event.relatedTarget; // The button that triggered the modal, appears in every posts
            console.log(button.value);
            if (!button) return;// Sanity check

            const topicId = button.getAttribute('data-bs-topicid'); // data attribute for topic ID
            const replyId = button.getAttribute('data-bs-replyid'); //data attribute for reply ID (optional, may be null)

            // Reset layout fields first so old selections clear
            reportModal.querySelector('form').reset();

            // Inject structural IDs into hidden fields
            const modalTopicInput = document.getElementById('modalTopicId');
            const modalReplyInput = document.getElementById('modalReplyId');

            if (modalTopicInput) modalTopicInput.value = topicId || ''; // let the input value be blank if no topic ID is found, to prevent accidental misreports
            if (modalReplyInput) modalReplyInput.value = replyId || ''; //same as above but for reply ID, which may not exist if reporting a topic instead of a reply
        });

        // Handle the AJAX submit event cleanly on individual Post pages
        const submitBtn = document.getElementById('btnSubmitReport'); // The submit button inside the modal
        if (submitBtn) {
            submitBtn.addEventListener('click', async function () {
                const form = reportModal.querySelector('form');

                if (!form.checkValidity()) {
                    form.reportValidity();
                    return;
                } // quick sanity check to ensure required fields are filled before attempting submission

                const formData = new FormData(form); // Create FormData from the form, which will include all input fields, including hidden ones for topic/reply IDs.

                // Target the layout verification token context
                const tokenInput = form.querySelector('input[name="__RequestVerificationToken"]')
                    || document.querySelector('input[name="__RequestVerificationToken"]');// First try to find the token within the form itself, but if it's not there (in case the form doesn't include it), fall back to searching the entire document.

                if (!tokenInput) {
                    showToast("An error occurred. Please refresh the page.", "danger");
                    return;
                } // If we can't find the token, we can't submit securely, so we alert the user and stop the submission process.

                try {
                    // Uses window.location.pathname so it talks directly to its own page model matching handler!
                    const response = await fetch(window.location.pathname + '?handler=Report', {
                        method: 'POST',
                        body: formData,
                        headers: {
                            'RequestVerificationToken': tokenInput.value
                        }
                    });// We use the fetch API to send the form data to the server asynchronously. The URL is constructed to target the current page's handler for reporting, and we include the verification token in the headers for security.

                    if (response.ok) {
                        showToast("Report submitted successfully.", "success");

                        const modalInstance = bootstrap.Modal.getInstance(reportModal); 
                        if (modalInstance) {
                            modalInstance.hide();
                        }// After a successful submission, we want to close the modal. We use Bootstrap's JS API to get the instance of the modal and call hide() on it.
                    } else {
                        showToast("Failed to submit report.", "danger"); // If the server responds with an error status, we show a failure toast to the user.
                    }
                } catch (error) {
                    showToast("A network error occurred.", "danger"); // If a network error occurs, we show a network error toast to the user.
                }
            });
        }
    }
});
function showToast(message, type = 'danger') {
    const container = document.getElementById('globalToastContainer');
    if (!container) return;

    // Create a unique ID for this specific toast instance
    const toastId = 'toast_' + Date.now();

    // Map your type string to Bootstrap's text-bg utility classes
    const bgClass = `text-bg-${type}`;

    // Build the exact markup from the Bootstrap documentation
    const toastHtml = `
        <div id="${toastId}" class="toast align-items-center ${bgClass} border-0" role="alert" aria-live="assertive" aria-atomic="true">
            <div class="d-flex">
                <div class="toast-body">
                    ${message}
                </div>
                <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button>
            </div>
        </div>
    `;

    
    container.insertAdjacentHTML('beforeend', toastHtml);   // Append the new toast to our global container

    
    const toastElement = document.getElementById(toastId);
    const bootstrapToast = new bootstrap.Toast(toastElement, {
        autohide: true,
        delay: 5000
    });// Initialize and display it using Bootstrap's JS API

    bootstrapToast.show();

    // Clean up the DOM element after it completely fades out
    toastElement.addEventListener('hidden.bs.toast', function () {
        toastElement.remove();
    });
}