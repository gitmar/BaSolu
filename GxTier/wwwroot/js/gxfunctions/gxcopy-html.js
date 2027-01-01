window.gxCopyHtml = async function (html) {

    const htmlBlob = new Blob(
        [html],
        { type: "text/html" }
    );

    const textBlob = new Blob(
        [html.replace(/<[^>]*>/g, "")],
        { type: "text/plain" }
    );

    await navigator.clipboard.write([
        new ClipboardItem({
            "text/html": htmlBlob,
            "text/plain": textBlob
        })
    ]);
};
window.gxDownloadHtml = function (html, filename) {
    const blob = new Blob([html], {
        type: "text/html;charset=utf-8"
    });

    const url = URL.createObjectURL(blob);

    const a = document.createElement("a");
    a.href = url;
    a.download = filename;
    a.click();

    URL.revokeObjectURL(url);
};