from pathlib import Path
from shutil import copy2
from PIL import Image

ids = '''c1a02b2e-367f-4586-ab61-652cc9a85a2d 6a209d75-47b4-4ec1-b7ad-2e6d862c14bc 0f589ef2-5628-409f-9425-4f90436c258b cebd7a3f-208c-4b32-9328-c1c8628d17d4 c52257fd-5798-42ae-9b57-1ff725a9327a 23d0e106-34f6-4a25-9c26-f82db63ba6dc 9d29d133-76e9-4b23-9fb3-a2b630c41328 00179b60-a476-42c3-ba65-b75cfed2797b 16f08ddb-9763-4f84-9010-ec5328666975 2755cba6-4cce-4e59-acfb-a5e8ff5d7769 48c0f7ef-2e94-451a-991a-f4d7bfec532f 7bfd5e91-c061-4048-af33-8e33dbd6a62c 93d0042b-5859-4608-85c3-2cdf43d4443b 31858263-899f-48d1-9d68-0f6e9f8a4a69 101e4ca3-1c40-4dac-8f6d-4ccf82982ddc 97d43177-69a7-4a76-9ca7-cd5fb32eeeac 5f50075f-e8d2-4f51-b37b-37c98033efe9 5301a4da-f620-4d99-a54b-def982b49037 79db502b-4548-426c-8678-e5c8e989a29e 9f510e7b-0866-4431-a7a1-c45f087ed59d'''.split()
source = Path('C:/Users/User/AppData/Local/Temp')
target = Path('Assets/Campus3D/Resources/Memes')
target.mkdir(parents=True, exist_ok=True)
for number, ident in enumerate(ids, 1):
    copy2(source / f'codex-clipboard-{ident}.png', target / f'{number:02}.png')

# The user explicitly requested a plain side-by-side join of photos 14 and 15.
left = Image.open(target / '14.png').convert('RGB')
right = Image.open(target / '15.png').convert('RGB')
height = max(left.height, right.height)
right = right.resize((round(right.width * height / right.height), height), Image.Resampling.LANCZOS)
canvas = Image.new('RGB', (left.width + right.width, height), 'white')
canvas.paste(left, (0, 0))
canvas.paste(right, (left.width, 0))
canvas.save(target / '14-15.png')
print('Imported 20 supplied pictures and joined 14+15 without cropping.')
