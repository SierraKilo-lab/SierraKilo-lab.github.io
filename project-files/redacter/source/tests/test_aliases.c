#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "../aliases.h"
static unsigned checks;
#define CHECK(expr) do { ++checks; if(!(expr)) { fprintf(stderr,"Aliases FAIL line %d: %s\n",__LINE__,#expr); exit(1); } } while(0)
static void restored(const PaMap *map,const wchar_t *reply,const wchar_t *expected,size_t unknown) {
    wchar_t *output=NULL; size_t unresolved=999;
    CHECK(pa_restore(map,reply,&output,&unresolved)==PA_OK);
    CHECK(output && wcscmp(output,expected)==0 && unresolved==unknown); free(output);
}
int main(void) {
    const wchar_t *source=L"山田様、青空社の佐藤です。山田様へ";
    RdModel model={0}; PaMap preview={0}, recorded={0}; wchar_t *output=NULL;
    const wchar_t *company=wcsstr(source,L"青空社"),*second=wcsstr(source,L"佐藤"),*repeat=wcsstr(source+2,L"山田");
    /* User scenario: same person repeats, a reply swaps sender and recipient. */
    CHECK(rd_add(&model,source,(size_t)(repeat-source),(size_t)(repeat-source)+2,RD_NAME)==RD_OK);
    CHECK(rd_add(&model,source,(size_t)(second-source),(size_t)(second-source)+2,RD_NAME)==RD_OK);
    CHECK(rd_add(&model,source,(size_t)(company-source),(size_t)(company-source)+3,RD_COMPANY)==RD_OK);
    CHECK(rd_add(&model,source,0,2,RD_NAME)==RD_OK);
    CHECK(pa_redact(&model,source,&output,&preview)==PA_OK);
    CHECK(wcscmp(output,L"[Name 01]様、[Company 01]の[Name 02]です。[Name 01]様へ")==0);
    CHECK(preview.count==3); free(output);
    CHECK(pa_clone(&recorded,&preview)==PA_OK);
    restored(&recorded,L"[Name 02]様、[Name 01]です。[Company]について返信します。",
        L"佐藤様、山田です。青空社について返信します。",0);
    restored(&recorded,L"[Name 01]様。[Name 02]様。[Name 01]様。",L"山田様。佐藤様。山田様。",0);
    restored(&recorded,L"[Name] / [Name 99] / [NAME 01]",L"[Name] / [Name 99] / [NAME 01]",3);
    restored(&recorded,L"[Name01] [Name_01] [Name-01]",L"[Name01] [Name_01] [Name-01]",3);
    restored(&recorded,L"未完の[Name 01",L"未完の[Name 01",1);
    restored(&recorded,L"[Other] 通常の文章 😀\r\n",L"[Other] 通常の文章 😀\r\n",0);
    restored(&recorded,L"",L"",0);
    /* Later edits to the preview do not overwrite the independently recorded map. */
    pa_dispose(&preview); model.count=0;
    CHECK(rd_add(&model,L"別人",0,2,RD_NAME)==RD_OK);
    CHECK(pa_redact(&model,L"別人",&output,&preview)==PA_OK); free(output);
    restored(&recorded,L"[Name 02]様、[Name 01]です。",L"佐藤様、山田です。",0);
    CHECK(pa_clone(&recorded,&preview)==PA_OK);
    restored(&recorded,L"[Name 01]",L"別人",0);
    restored(&recorded,L"[Name]",L"別人",0);
    pa_dispose(&recorded); pa_dispose(&preview);
    PaMap next_session={0}; size_t unresolved=0;
    CHECK(pa_restore(&next_session,L"[Name 01]",&output,&unresolved)==PA_INVALID && output==NULL);
    /* All default types produce exact, independently numbered tokens. */
    model.count=0;
    for(int i=7;i>=0;--i) CHECK(rd_add(&model,L"A B C D E F G H",(size_t)i*2,(size_t)i*2+1,(RdKind)i)==RD_OK);
    CHECK(pa_redact(&model,L"A B C D E F G H",&output,&preview)==PA_OK);
    CHECK(wcscmp(output,L"[Redacted 01] [Censored 01] [Company 01] [Name 01] [Noun 01] [TEL 01] [EMAIL 01] [Address 01]")==0);
    restored(&preview,output,L"A B C D E F G H",0); free(output); pa_dispose(&preview);
    /* Literal token strings in the original are never reused as generated aliases. */
    const wchar_t *literal=L"[Name 01] [Company] 山田 青空社";
    model.count=0; const wchar_t *name=wcsstr(literal,L"山田"); company=wcsstr(literal,L"青空社");
    CHECK(rd_add(&model,literal,(size_t)(name-literal),(size_t)(name-literal)+2,RD_NAME)==RD_OK);
    CHECK(rd_add(&model,literal,(size_t)(company-literal),(size_t)(company-literal)+3,RD_COMPANY)==RD_OK);
    CHECK(pa_redact(&model,literal,&output,&preview)==PA_OK);
    CHECK(wcscmp(output,L"[Name 01] [Company] [Name 02] [Company 01]")==0); free(output);
    restored(&preview,L"[Name 02] [Company 01]",L"山田 青空社",0);
    restored(&preview,L"[Company]",L"[Company]",1);
    pa_dispose(&preview);
    /* Replacements are one pass: text inside a restored value is not expanded again. */
    PaMap manual={0}; manual.count=2;
    wcscpy(manual.entries[0].token,L"[Name 01]"); manual.entries[0].value=L"[Company 01]"; manual.entries[0].kind=RD_NAME;
    wcscpy(manual.entries[1].token,L"[Company 01]"); manual.entries[1].value=L"青空社"; manual.entries[1].kind=RD_COMPANY;
    restored(&manual,L"[Name 01]",L"[Company 01]",0);
    /* No two-digit ceiling; identities remain distinct beyond 99. */
    wchar_t people[441];
    for(int i=0;i<110;++i) swprintf(people+i*4,5,L"X%03d",i);
    model.count=0;
    for(size_t i=0;i<110;++i) CHECK(rd_add(&model,people,i*4,i*4+4,RD_NAME)==RD_OK);
    CHECK(pa_redact(&model,people,&output,&preview)==PA_OK); free(output);
    CHECK(preview.count==110 && wcscmp(preview.entries[99].token,L"[Name 100]")==0);
    restored(&preview,L"[Name 110] / [Name 01]",L"X109 / X000",0);
    model.count=1; model.marks[0]=(RdMark){0,999,RD_NAME};
    CHECK(pa_redact(&model,L"bad",&output,&preview)==PA_INVALID && output==NULL && preview.count==110);
    wchar_t bad[]={0xd800,0};
    CHECK(pa_restore(&preview,bad,&output,&unresolved)==PA_INVALID && output==NULL);
    pa_dispose(&preview);
    /* A malicious or accidental repeated tag cannot cause unbounded allocation. */
    wchar_t large[10001]; for(size_t i=0;i<10000;++i) large[i]=L'x'; large[10000]=0;
    model.count=0; CHECK(rd_add(&model,large,0,10000,RD_NAME)==RD_OK);
    CHECK(pa_redact(&model,large,&output,&preview)==PA_OK); free(output);
    wchar_t *reply=calloc(1000*10+1,sizeof(wchar_t)); CHECK(reply!=NULL);
    for(size_t i=0;i<1000;++i) wcscat(reply,L"[Name 01]");
    CHECK(pa_restore(&preview,reply,&output,&unresolved)==PA_LIMIT && output==NULL);
    free(reply); pa_dispose(&preview);
    CHECK(preview.count==0 && recorded.count==0);
    printf("PASS: %u alias assertions (identity numbering / reply restoration / session maps / unknown tags / collisions / bounds)\n",checks);
    return 0;
}
