# Ali Environment

These six files are consecutive slices of the original RAR. Download all six with Git LFS before joining them. Keep them in the same directory. The GitHub source ZIP may contain small pointer files.

From the repository root, run this once with Git LFS installed.

    git lfs pull --include="Ali-Environment/*.rar.*"

Open a Windows Command Prompt in the Ali-Environment folder and run the following to restore the archive. Use a directory with at least 6 GB free and no existing output file.

    copy /b "Ali Environment.rar.001"+"Ali Environment.rar.002"+"Ali Environment.rar.003"+"Ali Environment.rar.004"+"Ali Environment.rar.005"+"Ali Environment.rar.006" "Ali Environment.rar"
    certutil -hashfile "Ali Environment.rar" SHA256

On macOS or Linux, run these commands in the same folder.

    cat "Ali Environment.rar."00[1-6] > "Ali Environment.rar"
    shasum -a 256 "Ali Environment.rar"

The restored archive should be 5,792,501,121 bytes. Verify the SHA-256 below before extracting with WinRAR or 7-Zip. Individual part hashes are in SHA256SUMS.txt.

    7404e43c17fd8e3ef16fc5f49329ab82af5a02ed1986a3c27e926713e2cb7f5e
