$(function () {
    $('#SignupForm').on('submit', function (e) {
        e.preventDefault();

        submit();
    })

    $('#SignupFormCancel').on('click', function (e) {
        e.preventDefault();

        clear();
    })
})

function submit() {

    const password = $('#SignupPassword').val();
    const confirmPassword = $('#SignupConfirmPassword').val();

    if (password !== confirmPassword) {
        toastr.error("Passwords do not match");
        return;
    }

    var userInfo = {
        FullName: $('#SignupFullName').val(),
        Username: $('#SignupUsername').val(),
        Password: $('#SignupPassword').val(),
        ConfirmPassword: $('#SignupConfirmPassword').val(),
        Email: $('#SignupEmail').val()
    };

    $('#SignupFormSubmit').prop('disabled', true);
    $('#SignupFormCancel').prop('disabled', true);

    var urll = '/api/auth/signup';

    $.ajax({
        method: 'POST',
        url: urll,
        data: JSON.stringify(userInfo),
        contentType: 'application/json',
        success: function (data) {
            toastr.success("Successfully Signed Up!");

            $('#SignupFullName').val('');
            $("#SignupUsername").val('');
            $('#SignupPassword').val('');
            $('#SignupConfirmPassword').val('');
            $('#SignupEmail').val('');
        },
        error: function (data) {
            showError("Error signing up", data);
        },
        complete: function (data) {
            $('#SignupFormSubmit').prop('disabled', false);
            $('#SignupFormCancel').prop('disabled', false);
        }
    })
}

function clear() {
    $('#SignupFullName').val("");
    $('#SignupUsername').val("");
    $('#SignupPassword').val("");
    $('#SignupConfirmPassword').val("");
    $('#SignupEmail').val("");
}
