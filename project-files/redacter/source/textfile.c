#include "textfile.h"
#include "redact.h"
#include <stdlib.h>
#include <stdio.h>
#include <string.h>
#include <limits.h>

static BOOL fail(wchar_t *error, size_t cap, const wchar_t *message) {
    if (error && cap) swprintf(error, cap, L"%ls", message);
    return FALSE;
}
BOOL text_load(const wchar_t *path, wchar_t **text, wchar_t *error, size_t cap) {
    *text = NULL;
    HANDLE file = CreateFileW(path, GENERIC_READ, FILE_SHARE_READ, NULL, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, NULL);
    if (file == INVALID_HANDLE_VALUE) return fail(error, cap, L"ファイルを開けませんでした。");
    LARGE_INTEGER size;
    if (!GetFileSizeEx(file, &size) || size.QuadPart > RD_MAX_TEXT * 4LL || size.QuadPart < 0) {
        CloseHandle(file); return fail(error, cap, L"ファイルが大きすぎます（原文は最大100万UTF-16コード単位）。");
    }
    DWORD n = (DWORD)size.QuadPart, read = 0;
    unsigned char *bytes = malloc((size_t)n + 2);
    if (!bytes) { CloseHandle(file); return fail(error, cap, L"メモリを確保できませんでした。"); }
    BOOL ok = ReadFile(file, bytes, n, &read, NULL);
    CloseHandle(file);
    if (!ok || read != n) { free(bytes); return fail(error, cap, L"ファイルを読み込めませんでした。"); }
    wchar_t *decoded = NULL;
    size_t length = 0;
    if (n >= 2 && bytes[0] == 0xff && bytes[1] == 0xfe && n % 2 == 0) {
        length = (n - 2) / 2;
        decoded = calloc(length + 1, sizeof(wchar_t));
        if (decoded) memcpy(decoded, bytes + 2, length * sizeof(wchar_t));
    } else {
        DWORD skip = n >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf ? 3 : 0;
        int count = n == skip ? 0 : MultiByteToWideChar(CP_UTF8, MB_ERR_INVALID_CHARS, (char *)bytes + skip, (int)(n - skip), NULL, 0);
        if (n != skip && count == 0) { free(bytes); return fail(error, cap, L"UTF-8またはBOM付きUTF-16LEのテキストを選んでください。"); }
        length = (size_t)count;
        decoded = calloc(length + 1, sizeof(wchar_t));
        if (decoded && count) MultiByteToWideChar(CP_UTF8, MB_ERR_INVALID_CHARS, (char *)bytes + skip, (int)(n - skip), decoded, count);
    }
    free(bytes);
    if (!decoded) return fail(error, cap, L"メモリを確保できませんでした。");
    if (length > RD_MAX_TEXT || !rd_valid_utf16(decoded, length)) {
        free(decoded); return fail(error, cap, L"未対応の文字列です。NUL文字や不正なUnicodeがないテキストを選んでください。");
    }
    /* Standard EDIT positions and model positions both use explicit CRLF. */
    size_t normalized = 0;
    for (size_t i = 0; i < length; ++i) {
        if (decoded[i] == L'\r') { ++normalized; if (i + 1 < length && decoded[i + 1] == L'\n') ++i; ++normalized; }
        else normalized += decoded[i] == L'\n' ? 2 : 1;
    }
    if (normalized > RD_MAX_TEXT) { free(decoded); return fail(error, cap, L"改行変換後の原文が100万UTF-16コード単位を超えます。"); }
    wchar_t *result = calloc(normalized + 1, sizeof(wchar_t));
    if (!result) { free(decoded); return fail(error, cap, L"メモリを確保できませんでした。"); }
    size_t out = 0;
    for (size_t i = 0; i < length; ++i) {
        if (decoded[i] == L'\r' || decoded[i] == L'\n') {
            if (decoded[i] == L'\r' && i + 1 < length && decoded[i + 1] == L'\n') ++i;
            result[out++] = L'\r'; result[out++] = L'\n';
        } else result[out++] = decoded[i];
    }
    free(decoded); *text = result; return TRUE;
}
BOOL text_save(const wchar_t *path, const wchar_t *text, wchar_t *error, size_t cap) {
    size_t length = wcslen(text);
    if (length > INT_MAX || !rd_valid_utf16(text, length)) return fail(error, cap, L"保存する文字列が不正です。");
    int count = length ? WideCharToMultiByte(CP_UTF8, WC_ERR_INVALID_CHARS, text, (int)length, NULL, 0, NULL, NULL) : 0;
    if (length && !count) return fail(error, cap, L"UTF-8への変換に失敗しました。");
    char *bytes = malloc((size_t)count + 1);
    if (!bytes) return fail(error, cap, L"メモリを確保できませんでした。");
    if (count) WideCharToMultiByte(CP_UTF8, WC_ERR_INVALID_CHARS, text, (int)length, bytes, count, NULL, NULL);
    wchar_t temp[32768];
    HANDLE file = INVALID_HANDLE_VALUE;
    for (unsigned i = 0; i < 100; ++i) {
        int written = swprintf(temp, 32768, L"%ls.redacter-%lu-%u.tmp", path, GetCurrentProcessId(), i);
        if (written < 0 || written >= 32768) break;
        file = CreateFileW(temp, GENERIC_WRITE, 0, NULL, CREATE_NEW, FILE_ATTRIBUTE_NORMAL, NULL);
        if (file != INVALID_HANDLE_VALUE) break;
        if (GetLastError() != ERROR_FILE_EXISTS) break;
    }
    if (file == INVALID_HANDLE_VALUE) { free(bytes); return fail(error, cap, L"保存先に書き込めません。フォルダや権限を確認してください。"); }
    DWORD written = 0;
    BOOL ok = WriteFile(file, bytes, (DWORD)count, &written, NULL) && written == (DWORD)count && FlushFileBuffers(file);
    CloseHandle(file); free(bytes);
    if (ok) ok = MoveFileExW(temp, path, MOVEFILE_REPLACE_EXISTING | MOVEFILE_WRITE_THROUGH);
    if (!ok) { DeleteFileW(temp); return fail(error, cap, L"保存に失敗しました。元のファイルは置き換えていません。"); }
    return TRUE;
}
