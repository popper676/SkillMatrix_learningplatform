// SkillMatrix File Upload Utilities

function setupFileUpload(config) {
    const {
        inputId,
        previewId,
        targetInputName,
        uploadEndpoint,
        acceptedTypes = "image/*",
        maxSizeMB = 5,
        showPreview = true
    } = config;

    const fileInput = document.getElementById(inputId);
    const preview = document.getElementById(previewId);
    const targetInput = document.querySelector(`input[name="${targetInputName}"]`);
    const uploadArea = fileInput?.closest('.upload-area');

    if (!fileInput || !preview || !targetInput) return;

    // Drag and drop functionality
    if (uploadArea) {
        ['dragenter', 'dragover', 'dragleave', 'drop'].forEach(eventName => {
            uploadArea.addEventListener(eventName, preventDefaults, false);
        });

        ['dragenter', 'dragover'].forEach(eventName => {
            uploadArea.addEventListener(eventName, () => uploadArea.classList.add('drag-over'), false);
        });

        ['dragleave', 'drop'].forEach(eventName => {
            uploadArea.addEventListener(eventName, () => uploadArea.classList.remove('drag-over'), false);
        });

        uploadArea.addEventListener('drop', handleDrop, false);
        uploadArea.addEventListener('click', () => fileInput.click());
    }

    // File input change
    fileInput.addEventListener('change', handleFileSelect);

    function preventDefaults(e) {
        e.preventDefault();
        e.stopPropagation();
    }

    function handleDrop(e) {
        const files = e.dataTransfer.files;
        if (files.length > 0) {
            fileInput.files = files;
            handleFileSelect();
        }
    }

    function handleFileSelect() {
        const file = fileInput.files[0];
        if (!file) return;

        // Validate file size
        if (file.size > maxSizeMB * 1024 * 1024) {
            preview.innerHTML = `<div class="text-danger small">File too large. Max ${maxSizeMB}MB allowed.</div>`;
            return;
        }

        uploadFile(file);
    }

    function uploadFile(file) {
        const formData = new FormData();
        formData.append('file', file);

        // Show upload progress
        preview.innerHTML = `
            <div class="upload-progress-container">
                <div class="spinner-border spinner-border-sm text-primary mb-1" role="status"></div>
                <div class="small text-muted">Uploading...</div>
                <div class="upload-progress mt-1" style="width: 0%"></div>
            </div>
        `;

        // Simulate progress (since we can't track real progress easily)
        let progress = 0;
        const progressBar = preview.querySelector('.upload-progress');
        const progressInterval = setInterval(() => {
            progress += Math.random() * 30;
            if (progress > 90) progress = 90;
            if (progressBar) progressBar.style.width = progress + '%';
        }, 200);

        fetch(uploadEndpoint, {
            method: 'POST',
            body: formData,
            headers: {
                'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value || ''
            }
        })
        .then(response => response.json())
        .then(data => {
            clearInterval(progressInterval);
            if (data.success) {
                targetInput.value = data.url;
                
                if (showPreview && uploadEndpoint.includes('Image')) {
                    preview.innerHTML = `
                        <img src="${data.url}" class="img-thumbnail" style="max-width: 80px; max-height: 80px;" />
                        <div class="text-success small mt-1"><i class="fas fa-check"></i> Uploaded</div>
                    `;
                } else {
                    preview.innerHTML = `<div class="text-success small"><i class="fas fa-check"></i> File uploaded successfully</div>`;
                }
            } else {
                preview.innerHTML = `<div class="text-danger small"><i class="fas fa-times"></i> ${data.message}</div>`;
            }
        })
        .catch(error => {
            clearInterval(progressInterval);
            preview.innerHTML = '<div class="text-danger small"><i class="fas fa-times"></i> Upload failed</div>';
        });
    }
}

// Initialize uploads when DOM is ready
document.addEventListener('DOMContentLoaded', function() {
    // Profile picture upload
    if (document.getElementById('profilePictureUpload')) {
        setupFileUpload({
            inputId: 'profilePictureUpload',
            previewId: 'profilePreview',
            targetInputName: 'Input.ProfilePictureUrl',
            uploadEndpoint: '/FileUpload/UploadImage',
            maxSizeMB: 5
        });
    }

    // Course thumbnail upload
    if (document.getElementById('thumbnailUpload')) {
        setupFileUpload({
            inputId: 'thumbnailUpload',
            previewId: 'thumbnailPreview',
            targetInputName: 'ThumbnailUrl',
            uploadEndpoint: '/FileUpload/UploadImage',
            maxSizeMB: 5
        });
    }

    // Module video upload
    if (document.getElementById('videoUpload')) {
        setupFileUpload({
            inputId: 'videoUpload',
            previewId: 'videoPreview',
            targetInputName: 'VideoUrl',
            uploadEndpoint: '/FileUpload/UploadVideo',
            acceptedTypes: 'video/*',
            maxSizeMB: 100,
            showPreview: false
        });
    }

    // Module image upload
    if (document.getElementById('imageUpload')) {
        setupFileUpload({
            inputId: 'imageUpload',
            previewId: 'imagePreview',
            targetInputName: 'ImageUrl',
            uploadEndpoint: '/FileUpload/UploadImage',
            maxSizeMB: 5
        });
    }
});
