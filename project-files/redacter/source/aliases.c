#include "aliases.h"
#include <stdlib.h>
#include <stdio.h>
#include <string.h>

void pa_dispose(PaMap *map) {
    if(!map) return;
    for(size_t i=0;i<map->count;++i) free(map->entries[i].value);
    memset(map,0,sizeof(*map));
}
PaError pa_clone(PaMap *destination, const PaMap *source) {
    if(!destination || !source || source->count>RD_MAX_MARKS) return PA_INVALID;
    if(destination==source) return PA_OK;
    PaMap copy={0};
    for(size_t i=0;i<source->count;++i) {
        if(!source->entries[i].value || !rd_tag(source->entries[i].kind)) { pa_dispose(&copy); return PA_INVALID; }
        size_t bytes=(wcslen(source->entries[i].value)+1)*sizeof(wchar_t);
        copy.entries[i]=source->entries[i];
        copy.entries[i].value=malloc(bytes);
        if(!copy.entries[i].value) { pa_dispose(&copy); return PA_MEMORY; }
        memcpy(copy.entries[i].value,source->entries[i].value,bytes); ++copy.count;
    }
    pa_dispose(destination); *destination=copy; return PA_OK;
}
PaError pa_redact(const RdModel *model, const wchar_t *source, wchar_t **output, PaMap *map) {
    if(!output || !map) return PA_INVALID;
    *output=NULL;
    wchar_t *validation=NULL;
    RdError valid=rd_render(model,source,&validation);
    if(valid!=RD_OK) return valid==RD_MEMORY ? PA_MEMORY : PA_INVALID;
    free(validation);
    PaMap next={0}; size_t mark_alias[RD_MAX_MARKS], ordinals[RD_KIND_COUNT]={0};
    size_t length=wcslen(source), total=length;
    for(size_t i=0;i<model->count;++i) {
        RdMark mark=model->marks[i]; size_t span=mark.end-mark.start, found=next.count;
        for(size_t j=0;j<next.count;++j) {
            if(next.entries[j].kind==mark.kind && wcslen(next.entries[j].value)==span &&
                wcsncmp(next.entries[j].value,source+mark.start,span)==0) { found=j; break; }
        }
        if(found==next.count) {
            PaAlias *alias=&next.entries[next.count]; alias->kind=mark.kind;
            alias->value=calloc(span+1,sizeof(wchar_t));
            if(!alias->value) { pa_dispose(&next); return PA_MEMORY; }
            memcpy(alias->value,source+mark.start,span*sizeof(wchar_t)); ++next.count;
            const wchar_t *base=rd_tag(mark.kind);
            alias->allow_plain=wcsstr(source,base)==NULL;
            /* Do not create a token already appearing literally in the original mail. */
            do {
                ++ordinals[mark.kind];
                int chars=swprintf(alias->token,PA_TOKEN_CAP,L"%.*ls %02zu]",(int)wcslen(base)-1,base,ordinals[mark.kind]);
                if(chars<0 || chars>=PA_TOKEN_CAP) { pa_dispose(&next); return PA_LIMIT; }
            } while(wcsstr(source,alias->token));
        }
        mark_alias[i]=found;
        total=total-span+wcslen(next.entries[found].token);
    }
    if(total>PA_MAX_OUTPUT) { pa_dispose(&next); return PA_LIMIT; }
    wchar_t *text=calloc(total+1,sizeof(wchar_t));
    if(!text) { pa_dispose(&next); return PA_MEMORY; }
    size_t read=0, written=0;
    for(size_t i=0;i<model->count;++i) {
        RdMark mark=model->marks[i]; const wchar_t *token=next.entries[mark_alias[i]].token;
        size_t span=mark.start-read, token_length=wcslen(token);
        memcpy(text+written,source+read,span*sizeof(wchar_t)); written+=span;
        memcpy(text+written,token,token_length*sizeof(wchar_t)); written+=token_length; read=mark.end;
    }
    memcpy(text+written,source+read,(length-read)*sizeof(wchar_t));
    pa_dispose(map); *map=next; *output=text; return PA_OK;
}
static const wchar_t *resolve(const PaMap *map, const wchar_t *token, size_t length) {
    for(size_t i=0;i<map->count;++i) {
        if(wcslen(map->entries[i].token)==length && wcsncmp(map->entries[i].token,token,length)==0) return map->entries[i].value;
    }
    /* AI may drop the number. Only a unique type can be safely restored then. */
    for(int kind=0;kind<RD_KIND_COUNT;++kind) {
        const wchar_t *base=rd_tag((RdKind)kind);
        if(wcslen(base)!=length || wcsncmp(base,token,length)!=0) continue;
        const wchar_t *value=NULL; size_t count=0;
        for(size_t i=0;i<map->count;++i) if(map->entries[i].kind==(RdKind)kind) {
            ++count; if(map->entries[i].allow_plain) value=map->entries[i].value;
        }
        return count==1 ? value : NULL;
    }
    return NULL;
}
static int standard_token(const wchar_t *token, size_t length) {
    for(int kind=0;kind<RD_KIND_COUNT;++kind) {
        const wchar_t *base=rd_tag((RdKind)kind); size_t n=wcslen(base)-1;
        int matches=length>n;
        for(size_t i=0;matches && i<n;++i) {
            wchar_t a=base[i],b=token[i];
            if(a>=L'A' && a<=L'Z') a+=L'a'-L'A';
            if(b>=L'A' && b<=L'Z') b+=L'a'-L'A';
            if(a!=b) matches=0;
        }
        if(matches && (token[n]==L']' || token[n]==L' ' || token[n]==L'_' || token[n]==L'-' ||
            (token[n]>=L'0' && token[n]<=L'9'))) return 1;
    }
    return 0;
}
PaError pa_restore(const PaMap *map, const wchar_t *reply, wchar_t **output, size_t *unresolved) {
    if(!output || !unresolved) return PA_INVALID;
    *output=NULL; *unresolved=0;
    if(!map || !map->count || map->count>RD_MAX_MARKS || !reply) return PA_INVALID;
    size_t n=wcslen(reply);
    if(n>RD_MAX_TEXT || !rd_valid_utf16(reply,n)) return PA_INVALID;
    size_t total=0, missing=0;
    for(int pass=0;pass<2;++pass) {
        size_t written=0;
        for(size_t i=0;i<n;) {
            size_t span=1; const wchar_t *value=NULL;
            if(reply[i]==L'[') {
                size_t end=i+1;
                while(end<n && end-i<PA_TOKEN_CAP && reply[end]!=L']' && reply[end]!=L'[' && reply[end]!=L'\r' && reply[end]!=L'\n') ++end;
                if(end<n && reply[end]==L']') {
                    span=end-i+1; value=resolve(map,reply+i,span);
                    if(!value && pass==0 && standard_token(reply+i,span)) ++missing;
                } else if(standard_token(reply+i,end-i)) {
                    span=end-i;
                    if(pass==0) ++missing;
                }
            }
            size_t add=value ? wcslen(value) : span;
            if(add>PA_MAX_OUTPUT-written) { free(*output); *output=NULL; return PA_LIMIT; }
            if(pass==1) memcpy(*output+written,value ? value : reply+i,add*sizeof(wchar_t));
            written+=add; i+=span;
        }
        if(pass==0) {
            total=written; *output=calloc(total+1,sizeof(wchar_t));
            if(!*output) return PA_MEMORY;
        }
    }
    *unresolved=missing; return PA_OK;
}
