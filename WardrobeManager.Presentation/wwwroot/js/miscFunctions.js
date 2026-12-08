// Normally you can do  this with onclick but sometimes you want to trigger it in code
function CloseModal(id) {
    let element = document.querySelector(`#${id}`);
    element.close();
}

function UpdateQueryParams(key, value) {
    // javascript is weird so i can't define what type the 'data' is 
    // for future reference, i expect the data to be a json object with 1-level of depth
    const params = new URLSearchParams(window.location.search);

    console.log(value)
    params.set(key, value)
    
    // updates/adds to query params, does not remove old ones
    history.replaceState(null, null, `${window.location.pathname}?${params.toString()}`);
}

// Copies plain text to the clipboard. Clipboard access needs a user
// gesture and a secure context; both hold when called from a button tap.
async function copyTextToClipboard(text) {
    await navigator.clipboard.writeText(text);
}

// Saves bytes received as base64 as a file on the user's device.
// Used for downloads the app fetches through its authenticated API
// client, where a plain link would not carry the credentials.
function downloadFile(fileName, contentType, base64Data) {
    const bytes = Uint8Array.from(atob(base64Data), c => c.charCodeAt(0));
    const blob = new Blob([bytes], { type: contentType });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
}

