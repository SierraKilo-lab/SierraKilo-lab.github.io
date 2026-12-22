#ifndef UNICODE
#define UNICODE
#endif
#ifndef _UNICODE
#define _UNICODE
#endif
#include <windows.h>
#include <commctrl.h>
#include <commdlg.h>
#include <stdlib.h>
#include <stdio.h>
#include "redact.h"
#include "textfile.h"
#include "aliases.h"

#define VERSION L"1.2.1"
enum { ID_OPEN=100, ID_SAMPLE, ID_EDIT, ID_HELP, ID_TAG_FIRST=200,
       ID_COPY=300, ID_SAVE, ID_REMOVE, ID_CLEAR, ID_SOURCE, ID_RESULT, ID_LIST,
       ID_RESTORE=400 };
enum { BTN_COPY=4+RD_KIND_COUNT, BTN_SAVE, BTN_REMOVE, BTN_CLEAR, BTN_COUNT };
static HWND sourceEdit, resultEdit, markList, statusLabel, leftLabel, rightLabel, listLabel;
static HWND buttons[BTN_COUNT];
static HWND restoreButton, restoreWindow, replyEdit, restoredEdit, restoreCopyButton, restoreStatus;
static HFONT font;
static HBRUSH backgroundBrush, panelBrush, resultBrush;
static COLORREF backgroundColor, textColor, accentColor;
static BOOL highContrast;
static RECT workArea;
static RdModel model;
static PaMap previewMap, latestMap;
static wchar_t *result;
static wchar_t *restoredReply;
static BOOL updating, locked, validResult;
static BOOL restoredValid;
static void open_restore(HWND hwnd);
static unsigned dpi = 96;
static int scale(int value) { return MulDiv(value, (int)dpi, 96); }
static void status(const wchar_t *message) { SetWindowTextW(statusLabel, message); }
static void error(HWND hwnd, const wchar_t *message) { MessageBoxW(hwnd, message, L"Redacter", MB_OK | MB_ICONWARNING); }
static wchar_t *get_source(void) {
    int n = GetWindowTextLengthW(sourceEdit);
    if (n < 0 || n > RD_MAX_TEXT) return NULL;
    wchar_t *text = calloc((size_t)n + 1, sizeof(wchar_t));
    if (text) GetWindowTextW(sourceEdit, text, n + 1);
    return text;
}
static void layout(HWND hwnd) {
    RECT rect; GetClientRect(hwnd, &rect);
    int w = rect.right, h = rect.bottom, m = scale(16), gap = scale(16);
    int half = (w - 2*m - gap)/2;
    MoveWindow(GetDlgItem(hwnd, 90), m, scale(10), w-2*m, scale(24), TRUE);
    int toolbarWidth=(w-2*m-scale(32))/5;
    for (int i = 0; i < 4; ++i) MoveWindow(buttons[i],m+i*(toolbarWidth+scale(8)),scale(42),toolbarWidth,scale(30),TRUE);
    MoveWindow(restoreButton,m+4*(toolbarWidth+scale(8)),scale(42),toolbarWidth,scale(30),TRUE);
    MoveWindow(GetDlgItem(hwnd, 95), m, scale(86), w-2*m, scale(20), TRUE);
    int tagWidth=(w-2*m-scale(24))/4;
    for(int i=0;i<RD_KIND_COUNT;++i)
        MoveWindow(buttons[4+i],m+(i%4)*(tagWidth+scale(8)),scale(112+(i/4)*40),tagWidth,scale(32),TRUE);
    MoveWindow(leftLabel, m, scale(198), half, scale(24), TRUE);
    MoveWindow(rightLabel, m+half+gap, scale(198), half, scale(24), TRUE);
    int bottom = h-scale(202), height = bottom-scale(224);
    if (height < scale(40)) height = scale(40);
    MoveWindow(sourceEdit, m, scale(224), half, height, TRUE);
    MoveWindow(resultEdit, m+half+gap, scale(224), half, height, TRUE);
    MoveWindow(GetDlgItem(hwnd,96),m,h-scale(190),half,scale(32),TRUE);
    MoveWindow(buttons[BTN_COPY], m+half+gap, h-scale(190), (half-scale(8))/2, scale(32), TRUE);
    MoveWindow(buttons[BTN_SAVE], m+half+gap+(half+scale(8))/2, h-scale(190), (half-scale(8))/2, scale(32), TRUE);
    MoveWindow(listLabel, m, h-scale(146), w-2*m, scale(20), TRUE);
    MoveWindow(markList, m, h-scale(120), w-2*m-scale(188), scale(72), TRUE);
    MoveWindow(buttons[BTN_REMOVE], w-m-scale(176), h-scale(120), scale(176), scale(32), TRUE);
    MoveWindow(buttons[BTN_CLEAR], w-m-scale(176), h-scale(80), scale(176), scale(32), TRUE);
    MoveWindow(statusLabel, m, h-scale(40), w-2*m, scale(36), TRUE);
    InvalidateRect(hwnd,NULL,TRUE);
}
static void refresh(void) {
    if (updating) return;
    updating = TRUE;
    wchar_t *text = get_source();
    free(result); result = NULL; validResult = FALSE;
    pa_dispose(&previewMap);
    SendMessageW(markList, LB_RESETCONTENT, 0, 0);
    if (text) {
        if(model.count && pa_redact(&model,text,&result,&previewMap)==PA_OK) validResult=TRUE;
        for (size_t i=0; i<model.count; ++i) {
            RdMark mark = model.marks[i];
            wchar_t snippet[42] = {0}, line[160];
            size_t count = mark.end-mark.start;
            if (count > 32) count = 32;
            if (count && text[mark.start+count-1] >= 0xd800 && text[mark.start+count-1] <= 0xdbff) --count;
            for (size_t j=0; j<count; ++j) snippet[j] = text[mark.start+j] == L'\r' || text[mark.start+j] == L'\n' ? L' ' : text[mark.start+j];
            const wchar_t *token=rd_tag(mark.kind);
            for(size_t j=0;j<previewMap.count;++j) {
                const PaAlias *alias=&previewMap.entries[j];
                if(alias->kind==mark.kind && wcslen(alias->value)==mark.end-mark.start &&
                    wcsncmp(alias->value,text+mark.start,mark.end-mark.start)==0) { token=alias->token; break; }
            }
            swprintf(line, 160, L"%zu. %ls  [%zu–%zu]  %ls%ls", i+1, token, mark.start, mark.end, snippet, mark.end-mark.start>count ? L"…" : L"");
            SendMessageW(markList, LB_ADDSTRING, 0, (LPARAM)line);
        }
    }
    SetWindowTextW(resultEdit, validResult ? result : L"");
    locked = model.count != 0;
    SendMessageW(sourceEdit, EM_SETREADONLY, locked, 0);
    SetWindowTextW(leftLabel, locked ? L"原文（範囲指定中・選択とコピーは可能）" : L"原文（貼り付け／入力）");
    wchar_t label[100];
    swprintf(label, 100, L"指定箇所：%zu / %d 件（一覧を選ぶと原文の位置を表示）", model.count, RD_MAX_MARKS);
    SetWindowTextW(listLabel, label);
    EnableWindow(buttons[BTN_COPY], validResult); EnableWindow(buttons[BTN_SAVE], validResult);
    EnableWindow(buttons[BTN_REMOVE], model.count > 0); EnableWindow(buttons[BTN_CLEAR], model.count > 0);
    EnableWindow(buttons[2], locked);
    EnableWindow(restoreButton,latestMap.count>0);
    free(text);
    updating = FALSE;
}
static void add_mark(HWND hwnd, RdKind kind) {
    DWORD start=0, end=0;
    SendMessageW(sourceEdit, EM_GETSEL, (WPARAM)&start, (LPARAM)&end);
    wchar_t *text = get_source();
    if (!text) { error(hwnd, L"原文を取得できませんでした。"); return; }
    RdError e = rd_add(&model, text, start, end, kind);
    free(text);
    const wchar_t *message = NULL;
    if (e == RD_EMPTY) message = L"原文の隠したい部分を選択してから、タグを指定してください。";
    else if (e == RD_OVERLAP) message = L"すでに指定した範囲と重なっています。一覧から既存の指定を取り消してください。";
    else if (e == RD_LIMIT) message = L"指定できる範囲は最大256件です。";
    else if (e != RD_OK) message = L"指定範囲が不正です。絵文字などを途中で分割せずに選択してください。";
    if (message) { error(hwnd, message); return; }
    refresh();
    status(L"範囲を追加しました。結果を確認し、隠し忘れがないことを確かめてからコピー／保存してください。");
    SetFocus(sourceEdit);
    SendMessageW(sourceEdit, EM_SETSEL, start, end);
}
static BOOL confirm_replace(HWND hwnd) {
    if (GetWindowTextLengthW(sourceEdit) == 0) return TRUE;
    return MessageBoxW(hwnd, L"現在の原文と範囲指定を置き換えます。続けますか？\n必要な変換結果は先にコピー／保存してください。", L"原文の置き換え", MB_YESNO | MB_ICONQUESTION | MB_DEFBUTTON2) == IDYES;
}
static void replace_source(const wchar_t *text) {
    updating = TRUE;
    model.count = 0; locked = FALSE;
    SendMessageW(sourceEdit, EM_SETREADONLY, FALSE, 0);
    SetWindowTextW(sourceEdit, text);
    SendMessageW(sourceEdit, EM_EMPTYUNDOBUFFER, 0, 0);
    updating = FALSE; refresh(); SetFocus(sourceEdit);
    status(L"原文を選択し、上の標準タグで隠す範囲を指定してください。自動検出は行いません。");
}
static BOOL clipboard_text(HWND hwnd, const wchar_t *text) {
    size_t bytes = (wcslen(text)+1)*sizeof(wchar_t);
    HGLOBAL block = GlobalAlloc(GMEM_MOVEABLE, bytes);
    if (!block) { error(hwnd, L"コピー用のメモリを確保できませんでした。"); return FALSE; }
    void *data = GlobalLock(block);
    if (!data) { GlobalFree(block); error(hwnd, L"コピー用のメモリを開けませんでした。"); return FALSE; }
    memcpy(data, text, bytes); GlobalUnlock(block);
    if (!OpenClipboard(hwnd)) { GlobalFree(block); error(hwnd, L"クリップボードを開けません。他のアプリの操作を終えてから再試行してください。"); return FALSE; }
    BOOL ok = EmptyClipboard() && SetClipboardData(CF_UNICODETEXT, block) != NULL;
    CloseClipboard();
    if (!ok) { GlobalFree(block); error(hwnd, L"結果をコピーできませんでした。"); return FALSE; }
    return TRUE;
}
static void copy_result(HWND hwnd) {
    if(!validResult || !result || !model.count) return;
    PaMap recorded={0};
    if(pa_clone(&recorded,&previewMap)!=PA_OK) { error(hwnd,L"復元用の対応表を記録できませんでした。"); return; }
    if(!clipboard_text(hwnd,result)) { pa_dispose(&recorded); return; }
    pa_dispose(&latestMap); latestMap=recorded; EnableWindow(restoreButton,TRUE);
    status(L"コピーしました。元の文字列との対応表を今回の起動中だけ記録しています。「AI返信を復元」から戻せます。");
}
static void save_result(HWND hwnd) {
    if (!validResult || !model.count) return;
    wchar_t path[MAX_PATH] = L"redacted.txt", message[256];
    OPENFILENAMEW dialog = {0};
    dialog.lStructSize=sizeof(dialog); dialog.hwndOwner=hwnd;
    dialog.lpstrFilter=L"テキスト (*.txt)\0*.txt\0すべてのファイル\0*.*\0";
    dialog.lpstrFile=path; dialog.nMaxFile=MAX_PATH; dialog.lpstrDefExt=L"txt";
    dialog.lpstrTitle=L"変換結果をUTF-8で保存";
    dialog.Flags=OFN_OVERWRITEPROMPT | OFN_PATHMUSTEXIST | OFN_NOCHANGEDIR;
    if (!GetSaveFileNameW(&dialog)) { if (CommDlgExtendedError()) error(hwnd,L"保存ダイアログを開けませんでした。"); return; }
    PaMap recorded={0};
    if(pa_clone(&recorded,&previewMap)!=PA_OK) { error(hwnd,L"復元用の対応表を記録できませんでした。"); return; }
    if (!text_save(path, result, message, 256)) { pa_dispose(&recorded); error(hwnd,message); return; }
    pa_dispose(&latestMap); latestMap=recorded; EnableWindow(restoreButton,TRUE);
    status(L"タグ付きの結果を保存しました。対応表はメモリにのみ記録し、ファイルには保存していません。");
}
static void open_source(HWND hwnd) {
    wchar_t path[MAX_PATH] = L"", message[256], *text=NULL;
    OPENFILENAMEW dialog={0};
    dialog.lStructSize=sizeof(dialog); dialog.hwndOwner=hwnd;
    dialog.lpstrFilter=L"テキスト (*.txt)\0*.txt\0すべてのファイル\0*.*\0";
    dialog.lpstrFile=path; dialog.nMaxFile=MAX_PATH;
    dialog.lpstrTitle=L"原文を開く（UTF-8 / UTF-16LE）";
    dialog.Flags=OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | OFN_NOCHANGEDIR;
    if (!GetOpenFileNameW(&dialog)) { if (CommDlgExtendedError()) error(hwnd,L"ファイル選択を開けませんでした。"); return; }
    if (!text_load(path,&text,message,256)) { error(hwnd,message); return; }
    if (confirm_replace(hwnd)) replace_source(text);
    free(text);
}
static void command(HWND hwnd, int id) {
    if(id>=ID_TAG_FIRST && id<ID_TAG_FIRST+RD_KIND_COUNT) {
        add_mark(hwnd,(RdKind)(id-ID_TAG_FIRST)); return;
    }
    switch(id) {
    case ID_RESTORE: open_restore(hwnd); break;
    case ID_COPY: copy_result(hwnd); break;
    case ID_SAVE: save_result(hwnd); break;
    case ID_OPEN: open_source(hwnd); break;
    case ID_SAMPLE:
        if (confirm_replace(hwnd)) replace_source(L"株式会社サンプル 山田太郎 様\r\n佐藤花子です。\r\n山田太郎 様へ面談のご相談です。\r\n電話: 090-1234-5678\r\nメール: taro@example.com\r\n住所: 東京都サンプル区1-2-3\r\n来週の月曜日に面談をお願いします。\r\n※これは動作確認用の架空の文章です。");
        break;
    case ID_EDIT:
        if (MessageBoxW(hwnd,L"原文の編集に戻るため、範囲指定をすべて解除します。\n必要な変換結果は先にコピー／保存してください。",L"原文を編集",MB_YESNO|MB_ICONQUESTION|MB_DEFBUTTON2)==IDYES) {
            model.count=0; refresh(); SetFocus(sourceEdit);
            status(L"編集できる状態に戻りました。編集後に範囲を指定し直してください。");
        }
        break;
    case ID_REMOVE: {
        LRESULT index=SendMessageW(markList,LB_GETCURSEL,0,0);
        if (index == LB_ERR) { error(hwnd,L"一覧から取り消す指定を選んでください。"); break; }
        rd_remove(&model,(size_t)index); refresh();
        status(L"選んだ指定を取り消しました。結果の内容を確認してください。"); break;
    }
    case ID_CLEAR:
        if (MessageBoxW(hwnd,L"範囲指定をすべて解除しますか？原文はそのまま残ります。",L"指定を解除",MB_YESNO|MB_ICONQUESTION|MB_DEFBUTTON2)==IDYES) {
            model.count=0; refresh(); status(L"範囲指定を解除しました。原文は編集できます。");
        }
        break;
    case ID_HELP:
        MessageBoxW(hwnd,
          L"1. 原文を入力／貼り付けるか、テキストを開きます。\n2. 隠す部分を選択し、上のタグで指定します。\n3. 番号付きの変換結果を確認してコピー／保存します。\n4. AIの返信は「AI返信を復元」の左欄に貼り付けます。\n\n標準タグ（Ctrl+1～8）：\n[Redacted] / [Censored] / [Company] / [Name]\n[Noun] / [TEL] / [EMAIL] / [Address]\n\n出力例：[Name 01]、[Name 02]。\n同じ種別・同じ文字列は同じ番号を使います。\n対応表は直前にコピー／保存した文章の分だけを、\n今回の起動中のメモリに保持します。終了すると失われます。\n新しい文章のコピー／保存で対応表は入れ替わります。\n\n範囲指定中の原文は読み取り専用です。\n「原文を編集」で指定を解除すると編集できます。\n\nCtrl+Shift+C: 結果をコピー    Ctrl+S: 結果を保存\nCtrl+O: 原文を開く    Ctrl+A: 入力欄の全選択\nCtrl+Shift+S: 名前を指定\n\n自動検出、AIへの自動送信は行いません。\n対応表や原文の自動保存、通信も行いません。",
          L"Redacter " VERSION L" — 使い方",MB_OK|MB_ICONINFORMATION); break;
    }
}
static LRESULT CALLBACK edit_proc(HWND edit, UINT message, WPARAM wp, LPARAM lp, UINT_PTR id, DWORD_PTR data) {
    (void)id; (void)data;
    if (message==WM_KEYDOWN && wp=='A' && (GetKeyState(VK_CONTROL)&0x8000)) { SendMessageW(edit,EM_SETSEL,0,-1); return 0; }
    if (message==WM_NCDESTROY) RemoveWindowSubclass(edit,edit_proc,1);
    return DefSubclassProc(edit,message,wp,lp);
}
static HWND control(HWND parent, const wchar_t *klass, const wchar_t *text, DWORD style, int id) {
    HWND child=CreateWindowExW(klass==NULL ? 0 : (wcscmp(klass,L"EDIT")==0 || wcscmp(klass,L"LISTBOX")==0 ? WS_EX_CLIENTEDGE : 0),
        klass,text,WS_CHILD|WS_VISIBLE|style,0,0,1,1,parent,(HMENU)(INT_PTR)id,GetModuleHandleW(NULL),NULL);
    if (child) SendMessageW(child,WM_SETFONT,(WPARAM)font,TRUE);
    return child;
}
static void draw_tag(const DRAWITEMSTRUCT *draw) {
    BOOL pressed=(draw->itemState&ODS_SELECTED)!=0;
    BOOL focused=(draw->itemState&ODS_FOCUS)!=0;
    COLORREF fill=highContrast ? GetSysColor(pressed ? COLOR_HIGHLIGHT : COLOR_BTNFACE) :
        (pressed ? RGB(210,238,240) : RGB(235,248,249));
    COLORREF border=highContrast ? GetSysColor(COLOR_WINDOWTEXT) :
        (focused ? RGB(58,132,143) : RGB(183,219,223));
    COLORREF ink=highContrast ? GetSysColor(pressed ? COLOR_HIGHLIGHTTEXT : COLOR_BTNTEXT) : RGB(32,70,78);
    FillRect(draw->hDC,&draw->rcItem,backgroundBrush);
    HBRUSH brush=CreateSolidBrush(fill);
    HPEN pen=CreatePen(PS_SOLID,focused ? scale(2) : 1,border);
    HGDIOBJ oldBrush=SelectObject(draw->hDC,brush), oldPen=SelectObject(draw->hDC,pen);
    RoundRect(draw->hDC,draw->rcItem.left,draw->rcItem.top,draw->rcItem.right,draw->rcItem.bottom,scale(8),scale(8));
    SelectObject(draw->hDC,oldPen); SelectObject(draw->hDC,oldBrush);
    DeleteObject(pen); DeleteObject(brush);
    wchar_t label[80]; GetWindowTextW(draw->hwndItem,label,80);
    SetBkMode(draw->hDC,TRANSPARENT); SetTextColor(draw->hDC,ink);
    HGDIOBJ oldFont=SelectObject(draw->hDC,font);
    RECT textRect=draw->rcItem;
    if(pressed) OffsetRect(&textRect,1,1);
    DrawTextW(draw->hDC,label,-1,&textRect,DT_CENTER|DT_VCENTER|DT_SINGLELINE|DT_NOPREFIX);
    if(focused && !(draw->itemState&ODS_NOFOCUSRECT)) {
        RECT focus=draw->rcItem; InflateRect(&focus,-scale(4),-scale(4)); DrawFocusRect(draw->hDC,&focus);
    }
    SelectObject(draw->hDC,oldFont);
}
enum { RS_INPUT=501, RS_OUTPUT, RS_COPY, RS_CLOSE, RS_INFO, RS_LEFT, RS_RIGHT, RS_STATUS };
static void restore_layout(HWND hwnd) {
    RECT rect; GetClientRect(hwnd,&rect);
    int w=rect.right,h=rect.bottom,m=scale(16),gap=scale(16),half=(w-2*m-gap)/2;
    MoveWindow(GetDlgItem(hwnd,RS_INFO),m,scale(12),w-2*m,scale(44),TRUE);
    MoveWindow(GetDlgItem(hwnd,RS_LEFT),m,scale(64),half,scale(24),TRUE);
    MoveWindow(GetDlgItem(hwnd,RS_RIGHT),m+half+gap,scale(64),half,scale(24),TRUE);
    MoveWindow(replyEdit,m,scale(94),half,max(scale(40),h-scale(194)),TRUE);
    MoveWindow(restoredEdit,m+half+gap,scale(94),half,max(scale(40),h-scale(194)),TRUE);
    MoveWindow(restoreStatus,m,h-scale(90),w-2*m,scale(40),TRUE);
    MoveWindow(restoreCopyButton,w-m-scale(310),h-scale(42),scale(176),scale(30),TRUE);
    MoveWindow(GetDlgItem(hwnd,RS_CLOSE),w-m-scale(124),h-scale(42),scale(124),scale(30),TRUE);
}
static void restore_update(void) {
    int n=GetWindowTextLengthW(replyEdit);
    free(restoredReply); restoredReply=NULL; restoredValid=FALSE;
    wchar_t *reply=n>=0 && n<=RD_MAX_TEXT ? calloc((size_t)n+1,sizeof(wchar_t)) : NULL;
    size_t unresolved=0;
    PaError e=PA_MEMORY;
    if(reply) {
        GetWindowTextW(replyEdit,reply,n+1);
        e=pa_restore(&latestMap,reply,&restoredReply,&unresolved);
    }
    free(reply);
    SetWindowTextW(restoredEdit,e==PA_OK ? restoredReply : L"");
    wchar_t message[180];
    if(e==PA_OK && unresolved) {
        swprintf(message,180,L"復元できないタグが%zu件あります。番号・大文字小文字を確認してください。あいまいな氏名は推測しません。",unresolved);
    } else if(e==PA_OK && n>0) {
        swprintf(message,180,L"対応表にあるタグを復元しました。宛先や本文を確認してからコピーしてください。");
        restoredValid=TRUE;
    } else if(e==PA_OK) swprintf(message,180,L"左にAIの返信を貼り付けてください。対応表はこのアプリを閉じると失われます。");
    else if(e==PA_LIMIT) swprintf(message,180,L"復元結果が上限を超えます。返信を短くして再試行してください。");
    else swprintf(message,180,L"入力を確認してください。文字の入力中は、確定後に復元結果を表示します。");
    SetWindowTextW(restoreStatus,message); EnableWindow(restoreCopyButton,restoredValid);
}
static LRESULT CALLBACK restore_proc(HWND hwnd, UINT message, WPARAM wp, LPARAM lp) {
    switch(message) {
    case WM_CREATE: {
        control(hwnd,L"STATIC",L"直前にコピー／保存したタグ付き文章の対応表で復元します。\n対応表は今回の起動中だけ有効です。AIへ自動送信する機能はありません。",SS_LEFT,RS_INFO);
        control(hwnd,L"STATIC",L"AIが返した文章（ここに貼り付け）",SS_LEFT,RS_LEFT);
        DWORD style=WS_TABSTOP|WS_VSCROLL|WS_HSCROLL|ES_MULTILINE|ES_AUTOVSCROLL|ES_AUTOHSCROLL|ES_NOHIDESEL;
        replyEdit=control(hwnd,L"EDIT",L"",style,RS_INPUT);
        control(hwnd,L"STATIC",L"元の氏名・会社名に戻した文章",SS_LEFT,RS_RIGHT);
        restoredEdit=control(hwnd,L"EDIT",L"",style|ES_READONLY,RS_OUTPUT);
        restoreStatus=control(hwnd,L"STATIC",L"",SS_LEFT,RS_STATUS);
        restoreCopyButton=control(hwnd,L"BUTTON",L"復元結果をコピー",WS_TABSTOP|BS_PUSHBUTTON,RS_COPY);
        HWND close=control(hwnd,L"BUTTON",L"閉じる",WS_TABSTOP|BS_PUSHBUTTON,RS_CLOSE);
        if(!replyEdit || !restoredEdit || !restoreStatus || !restoreCopyButton || !close) return -1;
        SendMessageW(replyEdit,EM_SETLIMITTEXT,RD_MAX_TEXT,0);
        SendMessageW(restoredEdit,EM_SETLIMITTEXT,PA_MAX_OUTPUT,0);
        if(!SetWindowSubclass(replyEdit,edit_proc,1,0) || !SetWindowSubclass(restoredEdit,edit_proc,1,0)) return -1;
        restore_update(); return 0;
    }
    case WM_GETMINMAXINFO: {
        MINMAXINFO *info=(MINMAXINFO *)lp;
        info->ptMinTrackSize.x=min(scale(860),workArea.right-workArea.left);
        info->ptMinTrackSize.y=min(scale(520),workArea.bottom-workArea.top); return 0;
    }
    case WM_SIZE: if(replyEdit && wp!=SIZE_MINIMIZED) restore_layout(hwnd); return 0;
    case WM_SETFOCUS: if(replyEdit) SetFocus(replyEdit); return 0;
    case WM_CTLCOLORSTATIC: case WM_CTLCOLOREDIT: {
        HDC dc=(HDC)wp; HWND child=(HWND)lp; SetTextColor(dc,textColor);
        if(child==replyEdit) { SetBkColor(dc,GetSysColor(COLOR_WINDOW)); return (LRESULT)panelBrush; }
        if(child==restoredEdit) { SetBkColor(dc,highContrast ? GetSysColor(COLOR_WINDOW) : RGB(248,253,253)); return (LRESULT)resultBrush; }
        SetBkColor(dc,backgroundColor); return (LRESULT)backgroundBrush;
    }
    case WM_COMMAND:
        if(LOWORD(wp)==RS_INPUT && HIWORD(wp)==EN_CHANGE) { restore_update(); return 0; }
        if(LOWORD(wp)==RS_INPUT && (HIWORD(wp)==EN_MAXTEXT || HIWORD(wp)==EN_ERRSPACE)) {
            error(hwnd,L"入力上限に達しました。返信が途中で切れていないか確認してください。"); return 0;
        }
        if(LOWORD(wp)==RS_COPY && HIWORD(wp)==BN_CLICKED) {
            if(restoredValid && restoredReply && clipboard_text(hwnd,restoredReply))
                SetWindowTextW(restoreStatus,L"復元した文章をコピーしました。Windowsのクリップボード履歴や同期はWindows側の設定に従います。");
            return 0;
        }
        if(LOWORD(wp)==RS_CLOSE || LOWORD(wp)==IDCANCEL) { SendMessageW(hwnd,WM_CLOSE,0,0); return 0; }
        break;
    case WM_CLOSE: DestroyWindow(hwnd); return 0;
    case WM_DESTROY:
        free(restoredReply); restoredReply=NULL; restoredValid=FALSE;
        replyEdit=restoredEdit=restoreCopyButton=restoreStatus=NULL; restoreWindow=NULL;
        EnableWindow(GetWindow(hwnd,GW_OWNER),TRUE); SetForegroundWindow(GetWindow(hwnd,GW_OWNER)); return 0;
    }
    return DefWindowProcW(hwnd,message,wp,lp);
}
static void open_restore(HWND hwnd) {
    if(!latestMap.count) { error(hwnd,L"先にタグ付きの変換結果をコピーまたは保存してください。その時点の対応表を記録します。"); return; }
    if(restoreWindow) { SetForegroundWindow(restoreWindow); return; }
    int w=min(scale(1080),workArea.right-workArea.left),h=min(scale(700),workArea.bottom-workArea.top);
    restoreWindow=CreateWindowExW(WS_EX_CONTROLPARENT,L"RedacterRestoreWindow",L"AI返信のタグを元の文字列へ — Redacter",WS_OVERLAPPEDWINDOW,
        workArea.left+(workArea.right-workArea.left-w)/2,workArea.top+(workArea.bottom-workArea.top-h)/2,w,h,hwnd,NULL,GetModuleHandleW(NULL),NULL);
    if(!restoreWindow) { error(hwnd,L"復元画面を開けませんでした。"); return; }
    EnableWindow(hwnd,FALSE); ShowWindow(restoreWindow,SW_SHOW); UpdateWindow(restoreWindow);
}
static LRESULT CALLBACK window_proc(HWND hwnd, UINT message, WPARAM wp, LPARAM lp) {
    switch(message) {
    case WM_CREATE: {
        font=CreateFontW(-scale(15),0,0,0,FW_NORMAL,FALSE,FALSE,FALSE,DEFAULT_CHARSET,OUT_DEFAULT_PRECIS,CLIP_DEFAULT_PRECIS,CLEARTYPE_QUALITY,DEFAULT_PITCH,L"Yu Gothic UI");
        if (!font) return -1;
        control(hwnd,L"STATIC",L"原文を貼る → 範囲を選ぶ → タグを指定 → 結果を確認してコピー／保存",SS_LEFT,90);
        const wchar_t *toolbar[]={L"原文を開く (&O)",L"例文を入れる",L"原文を編集",L"使い方 (&H)"};
        for(int i=0;i<4;++i) {
            buttons[i]=control(hwnd,L"BUTTON",toolbar[i],WS_TABSTOP|BS_PUSHBUTTON,ID_OPEN+i);
            if(!buttons[i]) return -1;
        }
        restoreButton=control(hwnd,L"BUTTON",L"AI返信を復元",WS_TABSTOP|BS_PUSHBUTTON,ID_RESTORE);
        if(!restoreButton) return -1;
        control(hwnd,L"STATIC",L"メール用の標準タグ  ·  範囲を選んで指定（Ctrl+1～8）",SS_LEFT,95);
        for(int i=0;i<RD_KIND_COUNT;++i) {
            buttons[4+i]=control(hwnd,L"BUTTON",rd_tag((RdKind)i),WS_TABSTOP|BS_OWNERDRAW,ID_TAG_FIRST+i);
            if(!buttons[4+i]) return -1;
        }
        const wchar_t *actions[]={L"結果をコピー",L"結果を保存",L"選んだ指定を取消",L"すべての指定を解除"};
        for(int i=0;i<4;++i) {
            buttons[BTN_COPY+i]=control(hwnd,L"BUTTON",actions[i],WS_TABSTOP|BS_PUSHBUTTON,ID_COPY+i);
            if(!buttons[BTN_COPY+i]) return -1;
        }
        control(hwnd,L"STATIC",L"指定の取り消しは下の一覧から行えます。",SS_LEFT,96);
        DWORD editStyle=WS_TABSTOP|WS_VSCROLL|WS_HSCROLL|ES_MULTILINE|ES_AUTOVSCROLL|ES_AUTOHSCROLL|ES_NOHIDESEL;
        leftLabel=control(hwnd,L"STATIC",L"",SS_LEFT,91);
        sourceEdit=control(hwnd,L"EDIT",L"",editStyle,ID_SOURCE);
        rightLabel=control(hwnd,L"STATIC",L"変換結果（コピー／保存する内容）",SS_LEFT,92);
        resultEdit=control(hwnd,L"EDIT",L"",editStyle|ES_READONLY,ID_RESULT);
        listLabel=control(hwnd,L"STATIC",L"",SS_LEFT,93);
        markList=control(hwnd,L"LISTBOX",L"",WS_TABSTOP|WS_VSCROLL|WS_HSCROLL|LBS_NOTIFY|LBS_NOINTEGRALHEIGHT,ID_LIST);
        statusLabel=control(hwnd,L"STATIC",L"",SS_LEFT,94);
        if(!sourceEdit || !resultEdit || !markList || !statusLabel || !leftLabel || !rightLabel || !listLabel) return -1;
        SendMessageW(sourceEdit,EM_SETLIMITTEXT,RD_MAX_TEXT,0);
        SendMessageW(resultEdit,EM_SETLIMITTEXT,PA_MAX_OUTPUT,0);
        SendMessageW(markList,LB_SETHORIZONTALEXTENT,scale(900),0);
        if(!SetWindowSubclass(sourceEdit,edit_proc,1,0) || !SetWindowSubclass(resultEdit,edit_proc,1,0)) return -1;
        refresh(); status(L"原文を入力してください。自動検出は行いません。例文でも試せます。");
        return 0;
    }
    case WM_GETMINMAXINFO: {
        MINMAXINFO *info=(MINMAXINFO *)lp;
        info->ptMinTrackSize.x=min(scale(960),workArea.right-workArea.left);
        info->ptMinTrackSize.y=min(scale(680),workArea.bottom-workArea.top); return 0;
    }
    case WM_DRAWITEM: {
        DRAWITEMSTRUCT *draw=(DRAWITEMSTRUCT *)lp;
        if(draw->CtlType==ODT_BUTTON && draw->CtlID>=ID_TAG_FIRST && draw->CtlID<ID_TAG_FIRST+RD_KIND_COUNT) {
            draw_tag(draw); return TRUE;
        }
        break;
    }
    case WM_CTLCOLORSTATIC: case WM_CTLCOLOREDIT: case WM_CTLCOLORLISTBOX: {
        HDC dc=(HDC)wp; HWND child=(HWND)lp;
        SetTextColor(dc,textColor);
        if(child==resultEdit) {
            SetBkColor(dc,highContrast ? GetSysColor(COLOR_WINDOW) : RGB(248,253,253));
            return (LRESULT)resultBrush;
        }
        if(child==sourceEdit || child==markList) {
            SetBkColor(dc,GetSysColor(COLOR_WINDOW)); return (LRESULT)panelBrush;
        }
        SetBkColor(dc,backgroundColor);
        if(GetDlgCtrlID(child)==95) SetTextColor(dc,accentColor);
        return (LRESULT)backgroundBrush;
    }
    case WM_PAINT: {
        PAINTSTRUCT paint; HDC dc=BeginPaint(hwnd,&paint);
        RECT rect; GetClientRect(hwnd,&rect);
        rect.left=scale(16); rect.right-=scale(16); rect.top=scale(78); rect.bottom=scale(80);
        HBRUSH line=CreateSolidBrush(highContrast ? GetSysColor(COLOR_WINDOWTEXT) : RGB(183,233,235));
        FillRect(dc,&rect,line); DeleteObject(line); EndPaint(hwnd,&paint); return 0;
    }
    case WM_SIZE: if(sourceEdit && wp!=SIZE_MINIMIZED) layout(hwnd); return 0;
    case WM_SETFOCUS: if(sourceEdit) SetFocus(sourceEdit); return 0;
    case WM_COMMAND:
        if(LOWORD(wp)==ID_SOURCE && HIWORD(wp)==EN_CHANGE && !updating) {
            refresh(); status(L"原文を選択し、タグボタンで隠す範囲を指定してください。"); return 0;
        }
        if(LOWORD(wp)==ID_SOURCE && (HIWORD(wp)==EN_MAXTEXT || HIWORD(wp)==EN_ERRSPACE)) {
            error(hwnd,L"入力上限（100万UTF-16コード単位）またはメモリ上限に達しました。原文がすべて入っているか確認してください。"); return 0;
        }
        if(LOWORD(wp)==ID_LIST && HIWORD(wp)==LBN_SELCHANGE) {
            LRESULT index=SendMessageW(markList,LB_GETCURSEL,0,0);
            if(index!=LB_ERR && (size_t)index<model.count) { RdMark m=model.marks[index]; SendMessageW(sourceEdit,EM_SETSEL,m.start,m.end); SendMessageW(sourceEdit,EM_SCROLLCARET,0,0); }
            return 0;
        }
        if(HIWORD(wp)==BN_CLICKED || HIWORD(wp)==1) { command(hwnd,LOWORD(wp)); return 0; }
        break;
    case WM_CLOSE:
        if(GetWindowTextLengthW(sourceEdit)>0 && MessageBoxW(hwnd,L"終了しますか？原文や範囲指定は自動保存されません。\n必要な結果は先にコピー／保存してください。",L"Redacterを終了",MB_YESNO|MB_ICONQUESTION|MB_DEFBUTTON2)!=IDYES) return 0;
        DestroyWindow(hwnd); return 0;
    case WM_DESTROY:
        if(restoreWindow) DestroyWindow(restoreWindow);
        pa_dispose(&previewMap); pa_dispose(&latestMap);
        free(result); result=NULL; if(font) DeleteObject(font); PostQuitMessage(0); return 0;
    }
    return DefWindowProcW(hwnd,message,wp,lp);
}
int WINAPI wWinMain(HINSTANCE instance, HINSTANCE previous, PWSTR cmd, int show) {
    (void)previous; (void)cmd;
    SetProcessDPIAware();
    HDC dc=GetDC(NULL); if(dc) { dpi=(unsigned)GetDeviceCaps(dc,LOGPIXELSX); ReleaseDC(NULL,dc); }
    if(!SystemParametersInfoW(SPI_GETWORKAREA,0,&workArea,0)) {
        workArea=(RECT){0,0,GetSystemMetrics(SM_CXSCREEN),GetSystemMetrics(SM_CYSCREEN)};
    }
    HIGHCONTRASTW contrast={0}; contrast.cbSize=sizeof(contrast);
    if(SystemParametersInfoW(SPI_GETHIGHCONTRAST,sizeof(contrast),&contrast,0)) highContrast=(contrast.dwFlags&HCF_HIGHCONTRASTON)!=0;
    backgroundColor=highContrast ? GetSysColor(COLOR_WINDOW) : RGB(243,250,250);
    textColor=highContrast ? GetSysColor(COLOR_WINDOWTEXT) : RGB(35,57,64);
    accentColor=highContrast ? textColor : RGB(53,115,126);
    backgroundBrush=CreateSolidBrush(backgroundColor);
    panelBrush=CreateSolidBrush(GetSysColor(COLOR_WINDOW));
    resultBrush=CreateSolidBrush(highContrast ? GetSysColor(COLOR_WINDOW) : RGB(248,253,253));
    if(!backgroundBrush || !panelBrush || !resultBrush) return 1;
    INITCOMMONCONTROLSEX common={sizeof(common),ICC_STANDARD_CLASSES}; InitCommonControlsEx(&common);
    WNDCLASSW klass={0}; klass.lpfnWndProc=window_proc; klass.hInstance=instance;
    klass.lpszClassName=L"RedacterReleaseWindow"; klass.hbrBackground=backgroundBrush;
    klass.hCursor=LoadCursorW(NULL,IDC_ARROW); klass.hIcon=LoadIconW(NULL,IDI_APPLICATION);
    if(!RegisterClassW(&klass)) return 1;
    WNDCLASSW restoreClass=klass; restoreClass.lpfnWndProc=restore_proc; restoreClass.lpszClassName=L"RedacterRestoreWindow";
    if(!RegisterClassW(&restoreClass)) return 1;
    int width=min(scale(1100),workArea.right-workArea.left), height=min(scale(790),workArea.bottom-workArea.top);
    int x=workArea.left+(workArea.right-workArea.left-width)/2;
    int y=workArea.top+(workArea.bottom-workArea.top-height)/2;
    HWND hwnd=CreateWindowExW(WS_EX_CONTROLPARENT,klass.lpszClassName,L"Redacter " VERSION,WS_OVERLAPPEDWINDOW,
        x,y,width,height,NULL,NULL,instance,NULL);
    if(!hwnd) { MessageBoxW(NULL,L"Redacterを起動できませんでした。",L"Redacter",MB_OK|MB_ICONERROR); return 1; }
    ACCEL keys[RD_KIND_COUNT+4];
    for(int i=0;i<RD_KIND_COUNT;++i) keys[i]=(ACCEL){FVIRTKEY|FCONTROL,(WORD)('1'+i),(WORD)(ID_TAG_FIRST+i)};
    keys[RD_KIND_COUNT]=(ACCEL){FVIRTKEY|FCONTROL|FSHIFT,'C',ID_COPY};
    keys[RD_KIND_COUNT+1]=(ACCEL){FVIRTKEY|FCONTROL|FSHIFT,'S',ID_TAG_FIRST+RD_NAME};
    keys[RD_KIND_COUNT+2]=(ACCEL){FVIRTKEY|FCONTROL,'S',ID_SAVE};
    keys[RD_KIND_COUNT+3]=(ACCEL){FVIRTKEY|FCONTROL,'O',ID_OPEN};
    HACCEL accelerators=CreateAcceleratorTableW(keys,(int)(sizeof(keys)/sizeof(keys[0])));
    ShowWindow(hwnd,show); UpdateWindow(hwnd);
    MSG message; int code;
    while((code=GetMessageW(&message,NULL,0,0))>0) {
        if(restoreWindow) {
            if(!IsDialogMessageW(restoreWindow,&message)) { TranslateMessage(&message); DispatchMessageW(&message); }
            continue;
        }
        if(!TranslateAcceleratorW(hwnd,accelerators,&message) && !IsDialogMessageW(hwnd,&message)) { TranslateMessage(&message); DispatchMessageW(&message); }
    }
    if(accelerators) DestroyAcceleratorTable(accelerators);
    DeleteObject(backgroundBrush); DeleteObject(panelBrush); DeleteObject(resultBrush);
    return code==-1 ? 1 : (int)message.wParam;
}
