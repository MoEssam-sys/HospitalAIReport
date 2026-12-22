window.downloadReportFile = async function (
    fileName,
    contentType,
    streamReference
) {
    const arrayBuffer =
        await streamReference.arrayBuffer();

    const blob = new Blob(
        [arrayBuffer],
        { type: contentType }
    );

    const url = URL.createObjectURL(blob);

    const anchor = document.createElement("a");

    anchor.href = url;
    anchor.download = fileName;

    document.body.appendChild(anchor);

    anchor.click();

    anchor.remove();

    URL.revokeObjectURL(url);
};


document.addEventListener("keydown", function (event) {

    if (!(event.target instanceof HTMLElement))
        return;

    const isChatInput =
        event.target.closest(".report-chat-input");

    if (!isChatInput)
        return;

    if (event.key !== "Enter")
        return;

    if (event.shiftKey || event.isComposing)
        return;

    event.preventDefault();

    if (event.repeat)
        return;

    const sendButton =
        document.querySelector(".report-chat-send");

    if (sendButton && !sendButton.disabled) {
        sendButton.click();
    }

}, true);

window.printHospitalReport = async function (
    title,
    columns,
    rows,
    isTruncated
) {

    const frame = document.createElement("iframe");

    frame.style.position = "fixed";
    frame.style.left = "-10000px";
    frame.style.top = "0";
    frame.style.width = "1200px";
    frame.style.height = "800px";
    frame.style.border = "0";

    await new Promise(resolve => {
        frame.onload = resolve;
        frame.src = "about:blank";
        document.body.appendChild(frame);
    });

    const doc = frame.contentDocument;

    doc.title = title;
    doc.documentElement.lang = "ar";
    doc.documentElement.dir = "rtl";

    const pageSize = columns.length > 10
        ? "A3 landscape"
        : "A4 landscape";

    const style = doc.createElement("style");

    style.textContent = `
        @page {
            size: ${pageSize};
            margin: 10mm;
        }

        body {
            font-family: Arial, Tahoma, sans-serif;
            font-size: 12px;
            color: #222;
        }

        h2 {
            text-align: center;
            margin-bottom: 15px;
        }

        table {
            width: 100%;
            border-collapse: collapse;
            table-layout: fixed;
        }

        th, td {
            border: 1px solid #aaa;
            padding: 7px;
            text-align: center;
            overflow-wrap: anywhere;
        }

        th {
            background-color: #eeeeee;
            font-weight: bold;
        }

        thead {
            display: table-header-group;
        }

        tr {
            break-inside: avoid;
            page-break-inside: avoid;
        }

        .report-info {
            margin-bottom: 15px;
            color: #555;
        }
    `;

    doc.head.appendChild(style);

    const heading = doc.createElement("h2");
    heading.textContent = title;
    doc.body.appendChild(heading);

    const info = doc.createElement("p");
    info.className = "report-info";
    info.textContent = "عدد الصفوف: " + rows.length;

    doc.body.appendChild(info);

    if (isTruncated) {

        const warning = doc.createElement("p");

        warning.textContent =
            "تنبيه: التقرير لا يحتوي على جميع النتائج بسبب الحد الأقصى للصفوف.";

        doc.body.appendChild(warning);
    }

    const table = doc.createElement("table");

    const thead = doc.createElement("thead");
    const headerRow = doc.createElement("tr");

    columns.forEach(column => {

        const th = doc.createElement("th");

        th.textContent = column;
        headerRow.appendChild(th);

    });

    thead.appendChild(headerRow);
    table.appendChild(thead);

    const tbody = doc.createElement("tbody");

    rows.forEach(row => {

        const tr = doc.createElement("tr");

        columns.forEach((column, index) => {

            const td = doc.createElement("td");

            td.textContent = row[index] ?? "";
            tr.appendChild(td);

        });

        tbody.appendChild(tr);

    });

    table.appendChild(tbody);
    doc.body.appendChild(table);

    const printWindow = frame.contentWindow;

    printWindow.addEventListener("afterprint", function () {
        frame.remove();
    }, { once: true });

    printWindow.focus();
    printWindow.print();
};
window.focusReportChatInput = function () {
    const input = document.querySelector(
        ".report-chat-input textarea, .report-chat-input input");

    if (input) {
        input.focus({ preventScroll: true });
    }
};

window.scrollReportChatToBottom = function (containerId) {
    const container = document.getElementById(containerId);

    if (container) {
        container.scrollTo({
            top: container.scrollHeight,
            behavior: "smooth"
        });
    }
};
