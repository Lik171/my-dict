# -*- coding: utf-8 -*-
import io
p = r'D:\CS\README.md'
d = io.open(p, encoding='utf-8').read()

repls = [
    ('点左侧「词库」→ 浏览 34 条公共词条，切到「我的词库」查看自己的词条',
     '点左侧「词库」→ 浏览 14085 条公共词条（含音标列），切到「我的词库」查看自己的词条'),
    ('| 查词 | 检索公共词库与个人词库，显示词条来源；未找到时可一键录入新词 |',
     '| 查词 | 检索公共词库与个人词库，分区显示音标/中文释义/英文释义/词组搭配/真题例句；未找到时可一键录入新词 |'),
    ('| 词库 | 顶部切换「公共词库 / 我的词库」，浏览全部词条，支持本地筛选；双击词条直接带到查词页 |',
     '| 词库 | 顶部切换「公共词库 / 我的词库」，浏览全部词条（单词/音标/中文/英文四列），支持本地筛选；双击词条直接带到查词页 |'),
]
for a, b in repls:
    if a in d:
        d = d.replace(a, b)
        print('REPLACED:', a[:30])
    else:
        print('NOT FOUND:', a[:30])

# 追加词库来源小节
marker = '\n---\n\n## 三、界面功能'
section = '''
---

## 词库说明（富信息四六级词库）

`data\\dictionary.txt` 内置 **14085 条**词条，制表符分隔 6 列：
`单词 / 音标 / 中文释义 / 英文释义 / 词组搭配 / 真题例句`

| 项目 | 说明 |
|------|------|
| 覆盖范围 | 四六级、考研、雅思、托福、GRE、高考全部考试词汇；四六级核心词 5924 条 |
| 音标 | 5774 条四六级词含英语音标 |
| 中文释义 | 全部词条均有，含词性与多个义项 |
| 英文释义 | 英文双解，来自 ECDICT 英英释义 |
| 词组搭配 | 500+ 高频短语人工精编 + 英文释义规则提取；无固定搭配的词用 `-` 占位 |
| 真题例句 | 5276 条四六级真题例句 + 中文翻译，来自 CETVocabulary 词表 |

数据来源为两个开源项目（ECDICT、CETVocabulary），由 `tools/data/build_dictionary.py` 合并生成；生成脚本随项目附带，可重复构建。运行时系统本身不依赖网络、不依赖任何第三方库。
'''
if marker in d and '## 词库说明' not in d:
    d = d.replace(marker, '\n' + section + marker, 1)
    print('ADDED 词库说明 section')
elif '## 词库说明' in d:
    print('SECTION ALREADY EXISTS')
else:
    print('MARKER NOT FOUND')

io.open(p, 'w', encoding='utf-8', newline='\n').write(d)
print('README done')
