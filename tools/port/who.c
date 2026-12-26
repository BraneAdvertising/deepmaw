/* LD_PRELOAD: who holds the memory. Samples one allocation in about every 256 KB, keeps the call stack until it is freed; SIGUSR2 or every 60 s writes live bytes by stack. */
/* gcc -O2 -fPIC -shared -o who.so tools/port/who.c -ldl -lpthread;  WHO_OUT=file LD_PRELOAD=who.so godot ... ;  python3 tools/port/who.py file.<pid> */
#define _GNU_SOURCE
#include <dlfcn.h>
#include <execinfo.h>
#include <malloc.h>
#include <pthread.h>
#include <stdio.h>
#include <stdlib.h>
#include <stdint.h>
#include <string.h>
#include <sys/mman.h>
#include <time.h>
#include <unistd.h>
static long STEP = 262144;
#define SLOTS (1<<20)
#define DEPTH 28
typedef struct { void *p; float w; int n; void *s[DEPTH]; } Rec;
static Rec *tab; static pthread_mutex_t mu = PTHREAD_MUTEX_INITIALIZER; static __thread long left = 262144; static __thread int in; static int on; static time_t last;
static void *(*r_malloc)(size_t); static void (*r_free)(void*); static void *(*r_calloc)(size_t,size_t); static void *(*r_realloc)(void*,size_t); static int (*r_pm)(void**,size_t,size_t); static void *(*r_aa)(size_t,size_t); static void *(*r_mm)(void*,size_t,int,int,int,off_t); static int (*r_mu)(void*,size_t);
static char boot[65536]; static size_t bootn;
static unsigned H(void *p) { return (unsigned)(((uintptr_t)p >> 4) * 11400714819323198485ull >> 44) & (SLOTS - 1); }
static void dump(void) { { char g[220]; const char *o = getenv("WHO_OUT"); snprintf(g, 220, "%s.%d.arenas", o ? o : "/tmp/who", getpid()); FILE *G = fopen(g, "w"); if (G) { malloc_info(0, G); fclose(G); } } char f[200]; const char *o = getenv("WHO_OUT"); snprintf(f, 200, "%s.%d", o ? o : "/tmp/who", getpid()); FILE *F = fopen(f, "w"); if (!F) return; for (int i = 0; i < SLOTS; i++) if (tab[i].p > (void*)1) { fprintf(F, "%.0f", tab[i].w); for (int k = 0; k < tab[i].n; k++) { Dl_info d; if (dladdr(tab[i].s[k], &d) && d.dli_fname) { const char *b = strrchr(d.dli_fname, '/'); fprintf(F, " %s:%s+%lx", b ? b + 1 : d.dli_fname, d.dli_sname ? d.dli_sname : "", (long)((char*)tab[i].s[k] - (char*)d.dli_fbase)); } else fprintf(F, " ?:"); } fputc('\n', F); } fclose(F); }
static void add(void *p, size_t n) { if (!on || !p || in) return; left -= n; if (left > 0) return; in = 1; float w = n > STEP ? n : STEP; left = STEP; Rec r; r.p = p; r.w = w; r.n = backtrace(r.s, DEPTH); pthread_mutex_lock(&mu); unsigned h = H(p); for (int i = 0; i < 64; i++, h = (h + 1) & (SLOTS - 1)) if (tab[h].p <= (void*)1 || tab[h].p == p) { tab[h] = r; break; } time_t t = time(0); if (t - last > (STEP < 262144 ? 4 : 45)) { last = t; dump(); } pthread_mutex_unlock(&mu); in = 0; }
static void del(void *p) { if (!on || !p || in) return; unsigned h = H(p); for (int i = 0; i < 64; i++, h = (h + 1) & (SLOTS - 1)) { void *q = tab[h].p; if (!q) return; if (q == p) { pthread_mutex_lock(&mu); if (tab[h].p == p) tab[h].p = (void*)1; pthread_mutex_unlock(&mu); return; } } }
static void init(void) { static int busy; if (r_malloc || busy) return; busy = 1; r_calloc = dlsym(RTLD_NEXT, "calloc"); r_free = dlsym(RTLD_NEXT, "free"); r_realloc = dlsym(RTLD_NEXT, "realloc"); r_pm = dlsym(RTLD_NEXT, "posix_memalign"); r_aa = dlsym(RTLD_NEXT, "aligned_alloc"); r_mm = dlsym(RTLD_NEXT, "mmap"); r_mu = dlsym(RTLD_NEXT, "munmap"); r_malloc = dlsym(RTLD_NEXT, "malloc"); busy = 0; }
__attribute__((constructor)) static void start(void) { init(); char c[4096] = {0}; FILE *f = fopen("/proc/self/cmdline", "r"); size_t n = f ? fread(c, 1, 4095, f) : 0; if (f) fclose(f); for (size_t i = 0; i < n; i++) if (!c[i]) c[i] = ' '; const char *b = strstr(c, "--path"); char e[512] = {0}; readlink("/proc/self/exe", e, 511); if (!b || !strcasestr(e, "godot")) return; if (getenv("WHO_STEP")) STEP = atol(getenv("WHO_STEP")); tab = mmap(0, sizeof(Rec) * (size_t)SLOTS, 3, MAP_PRIVATE | MAP_ANONYMOUS | MAP_NORESERVE, -1, 0); void *s[4]; backtrace(s, 4); last = time(0); on = 1; }
void *malloc(size_t n) { init(); if (!r_malloc) { void *p = boot + bootn; bootn += (n + 31) & ~15ul; return p; } void *p = r_malloc(n); add(p, n); return p; }
void *calloc(size_t a, size_t b) { if (!r_calloc) { init(); if (!r_calloc) { void *p = boot + bootn; bootn += (a * b + 31) & ~15ul; return p; } } void *p = r_calloc(a, b); add(p, a * b); return p; }
void free(void *p) { if ((char*)p >= boot && (char*)p < boot + sizeof boot) return; init(); del(p); r_free(p); }
void *realloc(void *p, size_t n) { init(); if ((char*)p >= boot && (char*)p < boot + sizeof boot) { void *q = malloc(n); memcpy(q, p, n < 1024 ? n : 1024); return q; } del(p); void *q = r_realloc(p, n); add(q, n); return q; }
int posix_memalign(void **o, size_t a, size_t n) { init(); int e = r_pm(o, a, n); if (!e) add(*o, n); return e; }
void *aligned_alloc(size_t a, size_t n) { init(); void *p = r_aa(a, n); add(p, n); return p; }
void *memalign(size_t a, size_t n) { static void *(*r)(size_t, size_t); if (!r) r = dlsym(RTLD_NEXT, "memalign"); void *p = r(a, n); add(p, n); return p; }
