#include <windows.h>
#include <stdlib.h>
#include <commctrl.h>
#include <windowsx.h>
#include <wchar.h>
#include <limits.h>

#define HOTKEY_SELECT 1

HWND hEdit = NULL;

enum {
    TOOL_ARROW = 1001,
    TOOL_NAME,
    TOOL_TEL
};

static int currentTool = TOOL_ARROW;
enum { EDIT_TOP = 46 };

typedef struct {
    DWORD start;
    DWORD end;
    const wchar_t *tag;
} RedactionMark;

enum { MAX_MARKS = 32, BUTTON_PREVIEW = 1101 };

static RedactionMark marks[MAX_MARKS];
static size_t markCount = 0;

static void AddMark(HWND hwnd, DWORD start, DWORD end, const wchar_t *tag)
{
    // 開始位置が小さい順に並ぶよう、挿入先を探す
    size_t pos = 0;
    while (pos < markCount && marks[pos].start < start) {
        pos++;
    }

    // 前後のマークと重なる場合は追加しない
    if ((pos > 0 && marks[pos - 1].end > start) ||
        (pos < markCount && end > marks[pos].start)) {
        MessageBoxW(hwnd, L"既存のマークと重なっています。",
                    L"Redacter", MB_OK);
        return;
    }

    if (markCount == MAX_MARKS) {
        MessageBoxW(hwnd, L"マークは最大32件です。", L"Redacter", MB_OK);
        return;
    }

    // 挿入先を空けるため、後ろから1つずつずらす
    for (size_t i = markCount; i > pos; i--) {
        marks[i] = marks[i - 1];
    }

    marks[pos] = (RedactionMark){ start, end, tag };
    markCount++;

    wchar_t title[80];
    wsprintfW(title, L"Redacter - マーク %u 件", (unsigned)markCount);
    SetWindowTextW(hwnd, title);
}

static LRESULT CALLBACK EditProc(
    HWND edit, UINT msg, WPARAM wParam, LPARAM lParam,
    UINT_PTR subclassId, DWORD_PTR refData
) {
    (void)refData;

    static POINT dragStart;
    static BOOL dragStarted = FALSE;

    if (msg == WM_LBUTTONDOWN) {
        dragStart.x = GET_X_LPARAM(lParam);
        dragStart.y = GET_Y_LPARAM(lParam);
        dragStarted = (currentTool != TOOL_ARROW);
    }

    if (msg == WM_CAPTURECHANGED || msg == WM_LBUTTONDBLCLK) {
        dragStarted = FALSE;
    }

    if (msg == WM_LBUTTONUP) {
        BOOL shouldReplace = dragStarted &&
            (GET_X_LPARAM(lParam) != dragStart.x ||
             GET_Y_LPARAM(lParam) != dragStart.y);
        dragStarted = FALSE;

        LRESULT result = DefSubclassProc(edit, msg, wParam, lParam);

        if (shouldReplace) {
            const wchar_t *tag = NULL;

            if (currentTool == TOOL_NAME) {
                tag = L"[name]";
            } else if (currentTool == TOOL_TEL) {
                tag = L"[TEL]";
            }

            DWORD start = 0, end = 0;
            SendMessageW(edit, EM_GETSEL, (WPARAM)&start, (LPARAM)&end);

            if (tag != NULL && start != end) {
                AddMark(GetParent(edit), start, end, tag);
            }
        }

        return result;
    }

    if (msg == WM_NCDESTROY) {
        RemoveWindowSubclass(edit, EditProc, subclassId);
    }

    if (msg == WM_CONTEXTMENU) {
        DWORD start = 0;
        DWORD end = 0;
        SendMessageW(edit, EM_GETSEL, (WPARAM)&start, (LPARAM)&end);

        // 何も選んでいなければ、標準の右クリックメニューに任せる
        if (start == end) {
            return DefSubclassProc(edit, msg, wParam, lParam);
        }

        HMENU menu = CreatePopupMenu();
        if (menu == NULL) {
            return DefSubclassProc(edit, msg, wParam, lParam);
        }

        enum { MENU_NAME = 1, MENU_TEL = 2 };

        if (!AppendMenuW(menu, MF_STRING, MENU_NAME, L"[name]") ||
            !AppendMenuW(menu, MF_STRING, MENU_TEL, L"[TEL]")) {
            DestroyMenu(menu);
            return DefSubclassProc(edit, msg, wParam, lParam);
        }

        POINT pos = { GET_X_LPARAM(lParam), GET_Y_LPARAM(lParam) };

        // Shift + F10 などで開いたときは、キャレット付近に表示する
        if (pos.x == -1 && pos.y == -1) {
            if (!GetCaretPos(&pos)) {
                pos = (POINT){ 10, 10 };
            }
            ClientToScreen(edit, &pos);
        }

        UINT choice = TrackPopupMenu(
            menu, TPM_RETURNCMD | TPM_NONOTIFY | TPM_RIGHTBUTTON,
            pos.x, pos.y, 0, edit, NULL
        );
        DestroyMenu(menu);

        if (choice == MENU_NAME) {
            SendMessageW(edit, EM_REPLACESEL, TRUE, (LPARAM)L"[name]");
        } else if (choice == MENU_TEL) {
            SendMessageW(edit, EM_REPLACESEL, TRUE, (LPARAM)L"[TEL]");
        }

        return 0;
    }

    // メニュー以外の処理は今までどおり
    return DefSubclassProc(edit, msg, wParam, lParam);
}

static void ShowPreview(HWND hwnd)
{
    if (markCount == 0) {
        MessageBoxW(hwnd, L"先に範囲をマークしてください。",
                    L"Redacter", MB_OK);
        return;
    }

    int length = GetWindowTextLengthW(hEdit);
    if (length <= 0 || length == INT_MAX) {
        return;
    }

    wchar_t *source = malloc(((size_t)length + 1) * sizeof *source);
    if (source == NULL) {
        MessageBoxW(hwnd, L"メモリを確保できませんでした。",
                    L"Redacter", MB_OK | MB_ICONERROR);
        return;
    }

    int copied = GetWindowTextW(hEdit, source, length + 1);
    size_t sourceLength = (size_t)copied;

    // 元の長さから、隠す部分を引いてタグの長さを足す
    size_t outputLength = sourceLength;
    for (size_t i = 0; i < markCount; i++) {
        RedactionMark m = marks[i];

        if (m.end > sourceLength) {
            free(source);
            MessageBoxW(hwnd, L"範囲を確認できませんでした。本文を確認してください。",
                        L"Redacter", MB_OK | MB_ICONERROR);
            return;
        }

        outputLength -= m.end - m.start;
        outputLength += wcslen(m.tag);
    }

    wchar_t *output = malloc((outputLength + 1) * sizeof *output);
    if (output == NULL) {
        free(source);
        MessageBoxW(hwnd, L"メモリを確保できませんでした。",
                    L"Redacter", MB_OK | MB_ICONERROR);
        return;
    }

    size_t readPos = 0;
    size_t writePos = 0;

    for (size_t i = 0; i < markCount; i++) {
        RedactionMark m = marks[i];

        // マークの手前までは原文をコピー
        while (readPos < m.start) {
            output[writePos++] = source[readPos++];
        }

        // タグを書き、原文ではマーク範囲を飛ばす
        for (const wchar_t *p = m.tag; *p != L'\0'; p++) {
            output[writePos++] = *p;
        }
        readPos = m.end;
    }

    // 最後のマークより後ろに残った原文をコピー
    while (readPos < sourceLength) {
        output[writePos++] = source[readPos++];
    }
    output[writePos] = L'\0';

    MessageBoxW(hwnd, output, L"変換プレビュー", MB_OK);

    free(output);
    free(source);
}

// ウィンドウに届くメッセージを処理する関数
LRESULT CALLBACK WindowProc(
    HWND hwnd,
    UINT msg,
    WPARAM wParam,
    LPARAM lParam
) {
    switch (msg) {
        case WM_DESTROY:
            UnregisterHotKey(hwnd, HOTKEY_SELECT);
            PostQuitMessage(0);
            return 0;

        case WM_SIZE: {
            int width = LOWORD(lParam);
            int height = HIWORD(lParam);

            if (hEdit != NULL) {
                MoveWindow(
                    hEdit,
                    10, EDIT_TOP,
                    width > 20 ? width - 20 : 0,
                    height > EDIT_TOP + 10 ? height - 10 : 0,
                    TRUE
                );
            }
            return 0;
        }

        case WM_HOTKEY: {
            if (wParam != HOTKEY_SELECT || hEdit == NULL) {
                return 0;
            }

            DWORD start = 0;
            DWORD end = 0;

            // 選択範囲の取得
            SendMessageW(
                hEdit,
                EM_GETSEL,
                (WPARAM)&start,
                (LPARAM)&end
            );

            // 文字が選択されていなければ処理しない
            if (start == end) {
                MessageBoxW(
                    hwnd,
                    L"文字を選択してください。",
                    L"Redacter",
                    MB_OK
                );
                return 0;
            }

            // 選択範囲を[name]に置換する
            SendMessageW(
                hEdit,
                EM_REPLACESEL,
                TRUE,
                (LPARAM)L"[name]"
            );
            return 0;
        }

        case WM_COMMAND: {
            if (hEdit != NULL && (HWND)lParam == hEdit && HIWORD(wParam) == EN_CHANGE) {
                if (markCount != 0) {
                    markCount = 0;
                    SetWindowTextW(hwnd, L"Redacter");
                }
                return 0;
            }

            int id = LOWORD(wParam);

            if (lParam != 0 && HIWORD(wParam) == BN_CLICKED &&
                id == BUTTON_PREVIEW) {
                ShowPreview(hwnd);
                return 0;
            }

            if (lParam != 0 && HIWORD(wParam) == BN_CLICKED &&
                (id == TOOL_ARROW || id == TOOL_NAME || id == TOOL_TEL)) {
                currentTool = id;
                return 0;
            }
            break;
        }
    }

    return DefWindowProcW(hwnd, msg, wParam, lParam);
}

// プログラムの開始地点
int WINAPI wWinMain(
    HINSTANCE hInstance,
    HINSTANCE hPrevInstance,
    PWSTR pCmdLine,
    int nCmdShow
) {
    const wchar_t CLASS_NAME[] = L"RedacterWindow";

    // ウィンドウクラスの設定
    WNDCLASSW wc = {0};

    wc.lpfnWndProc = WindowProc;
    wc.hInstance = hInstance;
    wc.lpszClassName = CLASS_NAME;
    wc.hbrBackground = (HBRUSH)(COLOR_WINDOW + 1);

    // ウィンドウクラスを登録
    if (!RegisterClassW(&wc)) {
        return 1;
    }

    // Redacter本体のウィンドウを作成
    HWND hwnd = CreateWindowExW(
        0,
        CLASS_NAME,
        L"Redacter",
        WS_OVERLAPPEDWINDOW,
        CW_USEDEFAULT, CW_USEDEFAULT,
        800, 500,
        NULL, NULL,
        hInstance, NULL
    );

    if (hwnd == NULL) {
        return 1;
    }

    // テキスト入力欄を作成
    hEdit = CreateWindowExW(
        0,
        L"EDIT",
        L"",
        WS_CHILD | WS_VISIBLE | WS_BORDER |
        ES_MULTILINE | ES_AUTOVSCROLL | WS_VSCROLL,
        10, 10,
        760, 430,
        hwnd,
        NULL,
        hInstance,
        NULL
    );

    if (hEdit == NULL) {
        return 1;
    }
    if (!SetWindowSubclass(hEdit, EditProc, 1, 0)) {
        MessageBoxW(hwnd,
                    L"右クリックメニューを設定できませんでした。",
                    L"Redacter", MB_OK | MB_ICONERROR);
        DestroyWindow(hwnd);
        return 1;
    }
    if (!RegisterHotKey(
        hwnd,
        HOTKEY_SELECT,
        MOD_CONTROL | MOD_SHIFT,
        'S'
    )) {
        MessageBoxW(hwnd, L"ホットキーの登録に失敗しました。",
                    L"Error", MB_OK);
    }

    const wchar_t *labels[] = { L"矢印", L"[name]", L"[TEL]" };

    for (int i = 0; i < 3; i++) {
        DWORD style = WS_CHILD | WS_VISIBLE | BS_AUTORADIOBUTTON | BS_PUSHLIKE;
        if (i == 0) {
            style |= WS_GROUP;
        }

        HWND button = CreateWindowExW(
            0, L"BUTTON", labels[i], style,
            10 + i * 86, 10, 80, 26,
            hwnd, (HMENU)(INT_PTR)(TOOL_ARROW + i), hInstance, NULL
        );

        if (button == NULL) {
            DestroyWindow(hwnd);
            return 1;
        }

        if (i == 0) {
            SendMessageW(button, BM_SETCHECK, BST_CHECKED, 0);
        }
    }

    if (CreateWindowExW(
        0, L"BUTTON", L"プレビュー",
        WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON,
        268, 10, 110, 26,
        hwnd, (HMENU)(INT_PTR)BUTTON_PREVIEW, hInstance, NULL
    ) == NULL) {
        DestroyWindow(hwnd);
        return 1;
    }

    // ウィンドウを表示
    ShowWindow(hwnd, nCmdShow);

    // メッセージループ
    MSG msg = {0};

    while (GetMessageW(&msg, NULL, 0, 0) > 0) {
        TranslateMessage(&msg);
        DispatchMessageW(&msg);
    }

    return (int)msg.wParam;
}
