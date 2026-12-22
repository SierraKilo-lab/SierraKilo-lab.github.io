#define UNICODE
#include <windows.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "../redact.h"
#include "../textfile.h"

static unsigned checks;
#define CHECK(expr) do { ++checks; if (!(expr)) { fprintf(stderr,"FAIL line %d: %s\n",__LINE__,#expr); exit(1); } } while(0)
static void expect(const RdModel *model, const wchar_t *source, const wchar_t *expected) {
    wchar_t *output=NULL;
    CHECK(rd_render(model,source,&output)==RD_OK);
    CHECK(output && wcscmp(output,expected)==0);
    free(output);
}
static void bytes_file(const wchar_t *path,const void *data,DWORD size) {
    HANDLE file=CreateFileW(path,GENERIC_WRITE,0,NULL,CREATE_ALWAYS,FILE_ATTRIBUTE_NORMAL,NULL);
    CHECK(file!=INVALID_HANDLE_VALUE);
    DWORD written;
    CHECK(WriteFile(file,data,size,&written,NULL) && written==size);
    CloseHandle(file);
}
int main(void) {
    RdModel model={0};
    /* Public mail preset contract: exact spelling, case, order, and output. */
    const wchar_t *mailTags[]={L"[Redacted]",L"[Censored]",L"[Company]",L"[Name]",L"[Noun]",L"[TEL]",L"[EMAIL]",L"[Address]"};
    CHECK(RD_KIND_COUNT==8);
    CHECK(rd_tag((RdKind)-1)==NULL);
    CHECK(rd_tag(RD_KIND_COUNT)==NULL);
    for(int i=0;i<8;++i) {
        CHECK(wcscmp(rd_tag((RdKind)i),mailTags[i])==0);
        model.count=0;
        CHECK(rd_add(&model,L"hidden",0,6,(RdKind)i)==RD_OK);
        expect(&model,L"hidden",mailTags[i]);
    }
    model.count=0;
    for(int i=7;i>=0;--i) CHECK(rd_add(&model,L"A B C D E F G H",(size_t)i*2,(size_t)i*2+1,(RdKind)i)==RD_OK);
    expect(&model,L"A B C D E F G H",L"[Redacted] [Censored] [Company] [Name] [Noun] [TEL] [EMAIL] [Address]");
    model.count=0;
    expect(&model,L"",L"");
    expect(&model,L"変更しない\r\nabc",L"変更しない\r\nabc");
    const wchar_t *text=L"山田太郎 様\r\n電話: 090-1234-5678\r\nメール: taro@example.com";
    const wchar_t *phone=wcsstr(text,L"090-"), *mail=wcsstr(text,L"taro@");
    CHECK(rd_add(&model,text,(size_t)(mail-text),wcslen(text),RD_EMAIL)==RD_OK);
    CHECK(rd_add(&model,text,0,4,RD_NAME)==RD_OK);
    CHECK(rd_add(&model,text,(size_t)(phone-text),(size_t)(phone-text)+13,RD_TEL)==RD_OK);
    expect(&model,text,L"[Name] 様\r\n電話: [TEL]\r\nメール: [EMAIL]");
    CHECK(model.marks[0].start==0 && model.marks[1].kind==RD_TEL);
    CHECK(rd_add(&model,text,0,4,RD_REDACTED)==RD_OVERLAP);
    CHECK(rd_add(&model,text,2,8,RD_REDACTED)==RD_OVERLAP);
    CHECK(rd_add(&model,text,0,0,RD_NAME)==RD_EMPTY);
    CHECK(rd_add(&model,text,8,4,RD_NAME)==RD_RANGE);
    CHECK(rd_add(&model,text,0,wcslen(text)+1,RD_NAME)==RD_RANGE);
    CHECK(rd_add(&model,text,4,5,RD_KIND_COUNT)==RD_INVALID);
    CHECK(rd_remove(&model,1));
    expect(&model,text,L"[Name] 様\r\n電話: 090-1234-5678\r\nメール: [EMAIL]");
    CHECK(!rd_remove(&model,2));
    CHECK(rd_remove(&model,0)); CHECK(rd_remove(&model,0));
    CHECK(model.count==0);
    CHECK(rd_add(&model,L"abcd",0,2,RD_NAME)==RD_OK);
    CHECK(rd_add(&model,L"abcd",2,4,RD_TEL)==RD_OK);
    expect(&model,L"abcd",L"[Name][TEL]");
    wchar_t emoji[]={L'A',0xd83d,0xde00,L'B',0};
    model.count=0;
    CHECK(rd_add(&model,emoji,1,2,RD_REDACTED)==RD_RANGE);
    CHECK(rd_add(&model,emoji,2,3,RD_REDACTED)==RD_RANGE);
    CHECK(rd_add(&model,emoji,1,3,RD_REDACTED)==RD_OK);
    expect(&model,emoji,L"A[Redacted]B");
    wchar_t broken[]={0xd83d,L'B',0};
    CHECK(!rd_valid_utf16(broken,2));
    wchar_t *output=(wchar_t *)1;
    CHECK(rd_render(&model,broken,&output)==RD_INVALID && output==NULL);
    model.count=1; model.marks[0]=(RdMark){4,9,RD_NAME};
    CHECK(rd_render(&model,L"abc",&output)==RD_INVALID && output==NULL);
    model.count=2; model.marks[0]=(RdMark){0,2,RD_NAME}; model.marks[1]=(RdMark){1,3,RD_TEL};
    CHECK(rd_render(&model,L"abc",&output)==RD_INVALID);
    model.count=0;
    wchar_t many[RD_MAX_MARKS+2];
    for(size_t i=0;i<RD_MAX_MARKS+1;++i) many[i]=L'x';
    many[RD_MAX_MARKS+1]=0;
    for(size_t i=0;i<RD_MAX_MARKS;++i) CHECK(rd_add(&model,many,i,i+1,RD_REDACTED)==RD_OK);
    CHECK(rd_add(&model,many,RD_MAX_MARKS,RD_MAX_MARKS+1,RD_REDACTED)==RD_LIMIT);
    CHECK(rd_render(&model,many,&output)==RD_OK);
    CHECK(wcslen(output)==RD_MAX_MARKS*10+1 && output[RD_MAX_MARKS*10]==L'x'); free(output);
    /* Exhaustively exercise one-interval placement, including both ends, against known concatenation. */
    for(size_t start=0;start<8;++start) for(size_t end=start+1;end<=8;++end) {
        model.count=0;
        CHECK(rd_add(&model,L"01234567",start,end,RD_NAME)==RD_OK);
        wchar_t expected[32]={0};
        wcsncpy(expected,L"01234567",start); wcscat(expected,L"[Name]"); wcscat(expected,L"01234567"+end);
        expect(&model,L"01234567",expected);
    }
    wchar_t *large=calloc(RD_MAX_TEXT+2,sizeof(wchar_t)); CHECK(large!=NULL);
    for(size_t i=0;i<RD_MAX_TEXT+1;++i) large[i]=L'a';
    model.count=0;
    CHECK(rd_render(&model,large,&output)==RD_INVALID);
    large[RD_MAX_TEXT]=0;
    CHECK(rd_add(&model,large,0,RD_MAX_TEXT,RD_REDACTED)==RD_OK);
    expect(&model,large,L"[Redacted]"); free(large);

    wchar_t tempdir[MAX_PATH], path[MAX_PATH], error[256], *loaded=NULL;
    CHECK(GetTempPathW(MAX_PATH,tempdir)>0);
    CHECK(GetTempFileNameW(tempdir,L"rct",0,path)!=0);
    CHECK(text_save(path,L"日本語\r\n[Name] 😀",error,256));
    CHECK(text_load(path,&loaded,error,256));
    CHECK(wcscmp(loaded,L"日本語\r\n[Name] 😀")==0); free(loaded);
    unsigned char utf8bom[]={0xef,0xbb,0xbf,'A','\n','B','\r','C','\r','\n','D'};
    bytes_file(path,utf8bom,sizeof(utf8bom));
    CHECK(text_load(path,&loaded,error,256)); CHECK(wcscmp(loaded,L"A\r\nB\r\nC\r\nD")==0); free(loaded);
    unsigned char utf16[]={0xff,0xfe,0x71,0x5c,0x30,0x75};
    bytes_file(path,utf16,sizeof(utf16));
    CHECK(text_load(path,&loaded,error,256)); CHECK(wcscmp(loaded,L"山田")==0); free(loaded);
    unsigned char bad[]={0xc0,0xaf}; bytes_file(path,bad,sizeof(bad));
    CHECK(!text_load(path,&loaded,error,256) && loaded==NULL);
    unsigned char nul[]={'a',0,'b'}; bytes_file(path,nul,sizeof(nul));
    CHECK(!text_load(path,&loaded,error,256) && loaded==NULL);
    unsigned char odd[]={0xff,0xfe,0x01}; bytes_file(path,odd,sizeof(odd));
    CHECK(!text_load(path,&loaded,error,256));
    unsigned char surrogate[]={0xff,0xfe,0x00,0xd8}; bytes_file(path,surrogate,sizeof(surrogate));
    CHECK(!text_load(path,&loaded,error,256));
    bytes_file(path,"",0);
    CHECK(text_load(path,&loaded,error,256) && loaded[0]==0); free(loaded);
    CHECK(text_save(path,L"before",error,256));
    CHECK(!text_save(path,broken,error,256));
    CHECK(text_load(path,&loaded,error,256)); CHECK(wcscmp(loaded,L"before")==0); free(loaded);
    wchar_t missing[MAX_PATH+32]; swprintf(missing,MAX_PATH+32,L"%ls\\missing\\result.txt",path);
    CHECK(!text_save(missing,L"do not truncate",error,256));
    CHECK(text_load(path,&loaded,error,256)); CHECK(wcscmp(loaded,L"before")==0); free(loaded);
    CHECK(DeleteFileW(path));
    printf("PASS: %u assertions (redaction / invalid ranges / UTF-16 / limits / file encodings / save failure)\n",checks);
    return 0;
}
