"""Testa o atualizador contra um GitHub falso (versão Debug). Uso: python testes/testar.py"""
import hashlib, http.server, json, os, shutil, subprocess, sys, tempfile, threading, time

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REPO = 'Kelven-Colombo/FotoPrint'
srv = {'versao': 'v1', 'dados': b'programa v1', 'sha': None, 'api': 200, 'cortar': False, 'sem_digest': False, 'baixadas': 0}

class H(http.server.BaseHTTPRequestHandler):
    def log_message(self, *a): pass
    def do_GET(self):
        base = f'http://127.0.0.1:{porta}'
        if self.path == f'/{REPO}/releases/latest':
            self.send_response(302)
            self.send_header('Location', f'{base}/{REPO}/releases' + (f"/tag/{srv['versao']}" if srv['versao'] else ''))
            self.end_headers()
        elif self.path.startswith(f'/api/repos/{REPO}/releases/tags/'):
            if srv['api'] != 200: self.send_error(srv['api']); return
            a = {'name': 'FotoPrint.exe', 'size': len(srv['dados']), 'browser_download_url': srv.get('url') or f"{base}/{REPO}/releases/download/{srv['versao']}/FotoPrint.exe"}
            if not srv['sem_digest']: a['digest'] = 'sha256:' + (srv['sha'] or hashlib.sha256(srv['dados']).hexdigest())
            self.mandar(json.dumps({'assets': [{'name': 'outro.txt'}, a]}).encode())
        elif '/releases/download/' in self.path:
            srv['baixadas'] += 1
            self.send_response(200); self.send_header('Content-Length', str(len(srv['dados']))); self.end_headers()
            self.wfile.write(srv['dados'][:3] if srv['cortar'] else srv['dados'])
        else: self.send_error(404)
    def mandar(self, b):
        self.send_response(200); self.send_header('Content-Length', str(len(b))); self.end_headers(); self.wfile.write(b)

s = http.server.ThreadingHTTPServer(('127.0.0.1', 0), H); porta = s.server_address[1]
threading.Thread(target=s.serve_forever, daemon=True).start()
subprocess.run(['dotnet', 'build', 'MC-Abridor.csproj', '-c', 'Debug', '-nologo', '-v', 'quiet'], cwd=RAIZ, check=True)
EXE = os.path.join(RAIZ, 'bin', 'Debug', 'net48', 'MC-Abridor.exe')
pasta = tempfile.mkdtemp(prefix='mcabridor')
prog = os.path.join(pasta, 'programas', 'fotoprint')

def rodar(servidor=None, cmd='--preparar'):
    f = os.path.join(pasta, 'saida.txt')
    if os.path.exists(f): os.remove(f)
    subprocess.run([EXE, cmd, 'fotoprint'], env={**os.environ, 'MCABRIDOR_PASTA': pasta, 'MCABRIDOR_SERVIDOR': servidor or f'http://127.0.0.1:{porta}'}, timeout=60)
    return open(f, encoding='utf-8').read().split('|') if os.path.exists(f) else None

falhas = 0
def confere(nome, obtido, esperado):
    global falhas
    ok = obtido == esperado
    falhas += not ok
    print('ok  ' if ok else 'ERRO', nome, '' if ok else f'\n     obtido:   {obtido}\n     esperado: {esperado}')

FORA = 'Não deu para procurar versão nova. Abrindo a que já está neste PC.'
try:
    confere('sem internet e nada instalado: erro', rodar('http://127.0.0.1:9')[0], 'erro')
    srv['versao'] = None
    confere('sem release publicada: erro claro', rodar()[1:], ['FileNotFoundException', 'O FotoPrint ainda não foi publicado.'])
    srv['versao'] = 'v1'
    confere('primeira instalação', rodar(), ['ok', 'v1', '', '', '', 'programa v1'])
    n = srv['baixadas']
    confere('já está na última', rodar(), ['ok', 'v1', '', '', '', 'programa v1'])
    confere('não baixa de novo', srv['baixadas'], n)
    confere('sem internet: usa a que tem', rodar('http://127.0.0.1:9'), ['ok', 'v1', '', '', FORA, 'programa v1'])
    srv.update(versao='v2', dados=b'programa v2', sha='0' * 64)
    confere('SHA errado: recusa', rodar(), ['ok', 'v1', '', '', FORA, 'programa v1'])
    srv.update(sha=None, sem_digest=True)
    confere('sem SHA: recusa', rodar(), ['ok', 'v1', '', '', FORA, 'programa v1'])
    srv.update(sem_digest=False, url='http://127.0.0.1:1/outro.exe')
    confere('endereço de outro lugar: recusa', rodar(), ['ok', 'v1', '', '', FORA, 'programa v1'])
    srv.update(url=None, cortar=True)
    confere('download cortado: recusa', rodar(), ['ok', 'v1', '', '', FORA, 'programa v1'])
    srv.update(cortar=False, api=403)
    confere('API no limite: usa a que tem', rodar(), ['ok', 'v1', '', '', FORA, 'programa v1'])
    srv['api'] = 200
    confere('não sobra lixo', sorted(os.listdir(prog)), ['FotoPrint.exe', 'estado.json'])
    with open(os.path.join(prog, 'FotoPrint.exe'), 'rb'):
        confere('aberto: não troca agora', rodar(), ['ok', 'v1', '', '', '', 'programa v1'])
    confere('atualiza', rodar(), ['ok', 'v2', 'v1', '', '', 'programa v2'])
    rodar(cmd='--voltar')
    confere('voltou e não reinstala a ruim', rodar(), ['ok', 'v1', '', 'v2', '', 'programa v1'])
    srv.update(versao='v3', dados=b'programa v3')
    confere('instala a próxima', rodar(), ['ok', 'v3', 'v1', '', '', 'programa v3'])
    os.remove(os.path.join(prog, 'FotoPrint.exe'))
    confere('troca interrompida: recupera e atualiza', rodar(), ['ok', 'v3', 'v1', '', '', 'programa v3'])
finally:
    s.shutdown(); shutil.rmtree(pasta, ignore_errors=True)
print('falhas:', falhas)
sys.exit(1 if falhas else 0)
