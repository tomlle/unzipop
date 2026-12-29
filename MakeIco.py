from pathlib import Path
import shutil
p=Path(__file__).resolve().parent
shutil.copyfile(p/'user-provided-icon'/'unzip-pop.ico',p/'src'/'UnziPop.ico')
