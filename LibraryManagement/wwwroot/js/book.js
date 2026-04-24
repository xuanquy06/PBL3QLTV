document.addEventListener("DOMContentLoaded", function () {
    const imageInput = document.getElementById("imageFile");
    const imagePreview = document.getElementById("bookImagePreview");
    const imageHint = document.getElementById("bookImagePasteHint");

    if (!imageInput || !imagePreview) {
        return;
    }

    function setPreviewFromFile(file) {
        if (!file || !file.type.startsWith("image/")) {
            return;
        }

        const objectUrl = URL.createObjectURL(file);
        imagePreview.innerHTML = "";

        const image = document.createElement("img");
        image.src = objectUrl;
        image.alt = "Ảnh bìa xem trước";
        image.className = "rounded shadow-sm";
        image.style.maxWidth = "180px";
        image.style.maxHeight = "240px";
        image.style.objectFit = "cover";

        image.addEventListener("load", function () {
            URL.revokeObjectURL(objectUrl);
        });

        imagePreview.appendChild(image);

        if (imageHint) {
            imageHint.textContent = "Ảnh đã được chọn. Bạn có thể dán ảnh khác để thay thế.";
        }
    }

    function assignFileToInput(file) {
        const transfer = new DataTransfer();
        transfer.items.add(file);
        imageInput.files = transfer.files;
        setPreviewFromFile(file);
    }

    imageInput.addEventListener("change", function () {
        const file = imageInput.files && imageInput.files[0];
        setPreviewFromFile(file);
    });

    document.addEventListener("paste", function (event) {
        const activeElement = document.activeElement;
        const isTypingField = activeElement &&
            (activeElement.tagName === "INPUT" || activeElement.tagName === "TEXTAREA") &&
            activeElement !== imageInput;

        if (isTypingField) {
            return;
        }

        const items = event.clipboardData && event.clipboardData.items;
        if (!items) {
            return;
        }

        for (const item of items) {
            if (item.type.startsWith("image/")) {
                const file = item.getAsFile();
                if (!file) {
                    return;
                }

                const extension = file.type === "image/png"
                    ? ".png"
                    : file.type === "image/webp"
                        ? ".webp"
                        : ".jpg";

                const renamedFile = new File([file], `pasted-book-cover${extension}`, { type: file.type });
                assignFileToInput(renamedFile);
                event.preventDefault();
                return;
            }
        }
    });
});
