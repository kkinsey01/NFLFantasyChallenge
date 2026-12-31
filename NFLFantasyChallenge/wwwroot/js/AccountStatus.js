$(function() {
    getAccountStatus();
})

function getAccountStatus() {
    let urll = '/api/Web/GetAccountStatus';

    $('#Statuses').hide();
    $.ajax({
        method: 'GET',
        url: urll,
        success: function (data) {
            fillAccountStatus(data);
            $('#Statuses').show();
        },
        error: function (data) {
            showError("Error getting account status", data);
        }
    })
}

function fillAccountStatus(accountStatus) {

    let lineup1badgeEle = $('#Lineup1Badge');
    let lineup1StatusEle = $('#Lineup1Status');
    if (accountStatus.Lineup1Status == "Creation") {
        lineup1badgeEle.addClass('bg-danger');
        lineup1StatusEle.text('Not Submitted');
    } else if (accountStatus.Lineup1Status == "Approval") {
        lineup1badgeEle.addClass('bg-warning');
        lineup1StatusEle.text('Pending Approval');
    } else if (accountStatus.Lineup1Status == "Finalized" || accountStatus.Lineup1Status == "Payment") {
        lineup1badgeEle.addClass('bg-success');
        lineup1StatusEle.text('Approved');
    }

    let balanceBadgeEle = $('#AccountBalanceBadge');
    let balanceStatusEle = $('#AccountBalanceStatus');
    if (accountStatus.Balance <= 0) {
        balanceBadgeEle.addClass('bg-success');
        balanceStatusEle.text('Paid');
    }
    else {
        balanceBadgeEle.addClass('bg-danger');
        balanceStatusEle.text('Unpaid');
    }
}