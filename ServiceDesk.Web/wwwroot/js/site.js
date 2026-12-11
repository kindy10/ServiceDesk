// Shared front-end helpers powered by jQuery and SweetAlert2
$(function () {
    // Intercept any form with a data-confirm attribute and ask the user via SweetAlert2
    $(document).on("submit", "form[data-confirm]", function (e) {
        const form = this;

        // Allow the form to submit normally once the user has confirmed
        if (form.dataset.confirmed === "true") {
            return;
        }

        e.preventDefault();

        const message = form.dataset.confirm || "Are you sure you want to continue?";
        const title = form.dataset.confirmTitle || "Please Confirm";

        Swal.fire({
            title: title,
            text: message,
            icon: "warning",
            showCancelButton: true,
            confirmButtonColor: "#dc2626",
            cancelButtonColor: "#64748b",
            confirmButtonText: "Yes, continue",
            cancelButtonText: "Cancel"
        }).then(function (result) {
            if (result.isConfirmed) {
                form.dataset.confirmed = "true";
                form.submit();
            }
        });
    });
});