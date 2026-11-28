# Ảnh tham chiếu nhân vật bằng FLUX.1-schnell (Black Forest Labs, Apache-2.0) qua Hugging Face Space miễn phí —
# dùng khi hết lượt tạo ảnh ElevenLabs trong ngày.
#   python -I Tools/Tripo/flux_ref.py "<prompt>" <out.png> [seed]
import os, shutil, sys
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
from gradio_client import Client

prompt, out = sys.argv[1], sys.argv[2]
seed = int(sys.argv[3]) if len(sys.argv) > 3 else 7
# Token Hugging Face đặt NGOÀI repo: %USERPROFILE%/.blackwood/hf_token
_tok = os.path.join(os.path.expanduser("~"), ".blackwood", "hf_token")
token = open(_tok, encoding="utf-8").read().strip() if os.path.exists(_tok) else None
c = Client("black-forest-labs/FLUX.1-schnell", verbose=False, **({"token": token} if token else {}))
res = c.predict(prompt, seed, False, 1024, 1024, 8, api_name="/infer")
img = res[0] if isinstance(res, (list, tuple)) else res
shutil.copy(img, out)
print("OK", out)
