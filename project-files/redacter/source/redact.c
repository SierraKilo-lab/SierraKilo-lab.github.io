#include "redact.h"
#include <stdint.h>
#include <stdlib.h>
#include <string.h>

static int high(wchar_t ch) { return ch >= 0xd800 && ch <= 0xdbff; }
static int low(wchar_t ch) { return ch >= 0xdc00 && ch <= 0xdfff; }
static int boundary(const wchar_t *s, size_t n, size_t pos) {
    return pos <= n && !(pos > 0 && pos < n && high(s[pos - 1]) && low(s[pos]));
}
const wchar_t *rd_tag(RdKind kind) {
    static const wchar_t *tags[] = {
        L"[Redacted]", L"[Censored]", L"[Company]", L"[Name]",
        L"[Noun]", L"[TEL]", L"[EMAIL]", L"[Address]"
    };
    return kind >= 0 && kind < RD_KIND_COUNT ? tags[kind] : NULL;
}
int rd_valid_utf16(const wchar_t *text, size_t length) {
    if (!text) return 0;
    for (size_t i = 0; i < length; ++i) {
        if (!text[i]) return 0;
        if (high(text[i])) {
            if (++i >= length || !low(text[i])) return 0;
        } else if (low(text[i])) return 0;
    }
    return 1;
}
RdError rd_add(RdModel *model, const wchar_t *source, size_t start, size_t end, RdKind kind) {
    if (!model || !source || !rd_tag(kind) || model->count > RD_MAX_MARKS) return RD_INVALID;
    size_t n = wcslen(source);
    if (n > RD_MAX_TEXT || !rd_valid_utf16(source, n)) return RD_INVALID;
    if (start == end) return RD_EMPTY;
    if (start > end || end > n || !boundary(source, n, start) || !boundary(source, n, end)) return RD_RANGE;
    size_t pos = 0;
    while (pos < model->count && model->marks[pos].start < start) ++pos;
    if ((pos && model->marks[pos - 1].end > start) ||
        (pos < model->count && end > model->marks[pos].start)) return RD_OVERLAP;
    if (model->count == RD_MAX_MARKS) return RD_LIMIT;
    memmove(model->marks + pos + 1, model->marks + pos, (model->count - pos) * sizeof(RdMark));
    model->marks[pos] = (RdMark){start, end, kind};
    ++model->count;
    return RD_OK;
}
int rd_remove(RdModel *model, size_t index) {
    if (!model || model->count > RD_MAX_MARKS || index >= model->count) return 0;
    memmove(model->marks + index, model->marks + index + 1, (model->count - index - 1) * sizeof(RdMark));
    --model->count;
    return 1;
}
RdError rd_render(const RdModel *model, const wchar_t *source, wchar_t **output) {
    if (!output) return RD_INVALID;
    *output = NULL;
    if (!model || !source || model->count > RD_MAX_MARKS) return RD_INVALID;
    size_t n = wcslen(source), size = n, previous = 0;
    if (n > RD_MAX_TEXT || !rd_valid_utf16(source, n)) return RD_INVALID;
    for (size_t i = 0; i < model->count; ++i) {
        RdMark m = model->marks[i];
        const wchar_t *tag = rd_tag(m.kind);
        if (!tag || m.start < previous || m.start >= m.end || m.end > n ||
            !boundary(source, n, m.start) || !boundary(source, n, m.end)) return RD_INVALID;
        size = size - (m.end - m.start) + wcslen(tag);
        previous = m.end;
    }
    if (size > SIZE_MAX / sizeof(wchar_t) - 1) return RD_MEMORY;
    wchar_t *result = malloc((size + 1) * sizeof(wchar_t));
    if (!result) return RD_MEMORY;
    size_t read = 0, written = 0;
    for (size_t i = 0; i < model->count; ++i) {
        RdMark m = model->marks[i];
        size_t span = m.start - read, taglen = wcslen(rd_tag(m.kind));
        memcpy(result + written, source + read, span * sizeof(wchar_t));
        written += span;
        memcpy(result + written, rd_tag(m.kind), taglen * sizeof(wchar_t));
        written += taglen;
        read = m.end;
    }
    memcpy(result + written, source + read, (n - read) * sizeof(wchar_t));
    result[written + n - read] = L'\0';
    *output = result;
    return RD_OK;
}
