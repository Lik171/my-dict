# -*- coding: utf-8 -*-
"""
四六级+考研/留学词库生成器
================================================
数据源：
  1. ECDICT (https://github.com/skywind3000/ECDICT)  -- 音标、中文释义、英文释义、考试标签
  2. CETVocabulary (https://github.com/exam-data/CETVocabulary) -- 真题例句 + 中文翻译

输出：data/dictionary.txt，制表符分隔 6 列：
  单词<TAB>音标<TAB>中文释义<TAB>英文释义<TAB>词组搭配<TAB>真题例句

词组搭配来源（三层）：
  ① 内置高频短语表（人工整理，质量最高）
  ② 从英文释义中提取 "动词+介词/副词" 结构（白名单严格过滤）
  ③ 兜底：从英文释义提取 "v. xxx" 短释义

所有字段内的换行统一替换为 " / "，确保每条记录恰好一行、字段间用 TAB 分隔。
本脚本只在构建期运行；生成的 dictionary.txt 是纯文本，运行时零依赖。
"""
import csv
import json
import os
import re
from collections import OrderedDict

BASE = os.path.dirname(os.path.abspath(__file__))
ECDICT = os.path.join(BASE, 'ecdict.csv')
CETJSON = os.path.join(BASE, 'cet_full_list.json')
OUT = os.path.join(BASE, '..', '..', 'data', 'dictionary.txt')

# 纳入的考试标签：四六级 + 高考 + 考研 + 雅思 + 托福 + GRE
EXAM_TAGS = {'gk', 'cet4', 'cet6', 'ky', 'ielts', 'toefl', 'gre'}
# 词频上限（ECDICT frq 越小越常用）；无词频的也保留（考试词表内）
MAX_FRQ = 30000

# ---------------- 高频短语搭配表（人工整理，四六级核心） ----------------
PHRASES = {
    'abandon': 'abandon oneself to 沉溺于；abandon hope 放弃希望',
    'ability': 'the ability to do sth 做某事的能力；to the best of one\'s ability 尽某人所能',
    'able': 'be able to 能够；be unable to 无法',
    'absent': 'be absent from 缺席；absent-minded 心不在焉的',
    'absorb': 'be absorbed in 全神贯注于；absorb energy 吸收能量',
    'accept': 'accept an invitation 接受邀请；accept responsibility 承担责任',
    'access': 'have access to 有权使用；gain access to 得以进入',
    'account': 'account for 解释；占比；take into account 考虑到；on account of 由于',
    'accustom': 'be accustomed to 习惯于；accustom oneself to 使自己习惯于',
    'accuse': 'accuse sb of sth 指控某人某事',
    'achieve': 'achieve success 取得成功；achieve one\'s goal 实现目标',
    'acquaint': 'be acquainted with 熟悉；acquaint sb with 使某人了解',
    'adapt': 'adapt to 适应；adapt sth for 为…改编',
    'add': 'add to 增加；add up to 合计为；add up 加起来',
    'adjust': 'adjust to 适应；adjust sth 调整某物',
    'admit': 'admit to 承认；be admitted to 被录取；admit doing 承认做过',
    'adopt': 'adopt a policy 采取政策；adopt a child 收养孩子',
    'advise': 'advise sb to do 建议某人做；advise against 劝阻',
    'affect': 'be affected by 受…影响',
    'afford': 'can afford to do 负担得起；can\'t afford 承担不起',
    'afraid': 'be afraid of 害怕；be afraid to do 不敢做',
    'agree': 'agree with 同意某人；agree to 同意某事；agree on 就…达成一致',
    'aim': 'aim at 瞄准；aim to do 旨在做；be aimed at 针对',
    'allow': 'allow for 考虑到；allow sb to do 允许某人做',
    'apologize': 'apologize to sb for sth 因某事向某人道歉',
    'appeal': 'appeal to 吸引；呼吁；appeal against 上诉',
    'apply': 'apply for 申请；apply to 适用于；apply oneself to 致力于',
    'appoint': 'appoint sb as 任命某人为；appoint a time 约定时间',
    'appreciate': 'I would appreciate it if… 如果…将不胜感激',
    'approach': 'an approach to 处理…的方法；approach sb 接近某人',
    'approve': 'approve of 赞成；be approved by 被…批准',
    'arise': 'arise from 由…产生；给…带来',
    'arrive': 'arrive at/in 到达；arrive at a conclusion 得出结论',
    'ashamed': 'be ashamed of 为…感到羞愧',
    'ask': 'ask for 请求；ask sb to do 请某人做',
    'assist': 'assist sb with sth 协助某人某事；assist in 参与',
    'associate': 'associate A with B 把A与B联系起来；be associated with 与…有关',
    'assume': 'assume responsibility 承担责任；assume that 假定',
    'attach': 'attach importance to 重视；be attached to 附属于；喜爱',
    'attack': 'attack on 对…的攻击；be attacked by 被…袭击',
    'attempt': 'attempt to do 试图做；make an attempt at 尝试',
    'attend': 'attend to 照料；attend a meeting 参加会议',
    'attitude': 'attitude towards/to 对…的态度',
    'attract': 'attract attention 吸引注意；be attracted to 被…吸引',
    'avoid': 'avoid doing 避免做；avoid the risk of 避免…的风险',
    'award': 'award sb sth 授予某人某物；be awarded for 因…获奖',
    'aware': 'be aware of 意识到；become aware that 逐渐意识到',
    'base': 'be based on 以…为基础；base A on B 把A建立在B上',
    'bear': 'bear in mind 牢记；bear responsibility 承担责任；can\'t bear 无法忍受',
    'believe': 'believe in 信仰；相信…的存在；believe that 认为',
    'belong': 'belong to 属于',
    'benefit': 'benefit from 从…受益；be of benefit to 对…有益',
    'blame': 'blame sb for sth 因某事责备某人；be to blame for 应对…负责',
    'break': 'break out 爆发；break down 故障；崩溃；break up 分手；解散；break through 突破',
    'bring': 'bring about 带来；导致；bring up 抚养；提出；bring forward 提出',
    'build': 'build up 建立；增强；be built on 建立在…基础上',
    'burst': 'burst into 突然开始；burst out 突然…起来',
    'buy': 'buy sth for sb 给某人买某物；buy into 买进',
    'call': 'call for 需要；要求；call off 取消；call on 拜访；号召；call up 打电话',
    'calm': 'calm down 冷静下来；calm sb down 使某人平静',
    'care': 'care for 关心；喜欢；care about 在乎；take care of 照顾',
    'carry': 'carry out 执行；carry on 继续；carry away 带走；使着迷',
    'catch': 'catch up with 赶上；catch sight of 看见；catch on 理解；流行',
    'cause': 'cause sb to do 导致某人做；the cause of …的原因',
    'change': 'change into 变成；change A for B 用A换B；change one\'s mind 改变主意',
    'charge': 'charge sb with 指控；in charge of 负责；free of charge 免费',
    'choose': 'choose to do 选择做；choose from 从…中选择',
    'come': 'come about 发生；come across 偶遇；come up with 想出；come to 总计；苏醒；come true 实现',
    'commit': 'commit oneself to 致力于；commit a crime 犯罪',
    'compare': 'compare A with B 比较；compare A to B 把A比作B；compared to/with 与…相比',
    'compete': 'compete with/against 与…竞争；compete for 争夺',
    'complain': 'complain about/of 抱怨；complain to sb 向某人投诉',
    'concentrate': 'concentrate on 专注于；concentrate one\'s attention on 把注意力集中于',
    'concern': 'be concerned about 关心；as far as …is concerned 就…而言',
    'conclude': 'conclude that 得出结论；conclude with 以…结束',
    'conduct': 'conduct research 进行研究；conduct oneself 表现',
    'confess': 'confess to 承认；坦白',
    'confidence': 'have confidence in 对…有信心；with confidence 自信地',
    'confine': 'confine to 限制在；be confined to 局限于',
    'confirm': 'confirm that 确认；be confirmed as 被确认为',
    'conflict': 'conflict with 与…冲突；in conflict with 与…冲突',
    'conform': 'conform to 遵守；符合',
    'confuse': 'confuse A with B 把A与B混淆；be confused about 对…困惑',
    'connect': 'connect A with B 连接；be connected to 与…相连',
    'consider': 'consider doing 考虑做；be considered as 被认为是；consider…to be 认为…是',
    'consist': 'consist of 由…组成；consist in 在于',
    'constant': 'constant pressure 持续的压力；be constant to 忠于',
    'contribute': 'contribute to 有助于；贡献；contribute sth to 向…捐献',
    'convince': 'convince sb of sth 使某人相信；be convinced that 确信',
    'cope': 'cope with 应对；处理',
    'count': 'count on 依靠；count in 算入；count out 不算在内',
    'credit': 'credit card 信用卡；be credited to 归功于；give credit to 称赞',
    'cut': 'cut down 削减；cut off 切断；cut out 删除；cut in 插嘴',
    'deal': 'deal with 处理；deal in 经营；a great deal of 大量',
    'decide': 'decide on 决定；decide to do 决定做',
    'declare': 'declare war on 向…宣战；declare that 宣称',
    'decline': 'decline an invitation 谢绝邀请；a decline in …的下降',
    'defend': 'defend against 防御；defend one\'s rights 维护权利',
    'define': 'define A as B 把A定义为B',
    'delay': 'delay doing 推迟做；without delay 立即',
    'deliver': 'deliver a speech 发表演讲；deliver goods 送货',
    'demand': 'demand that 要求；in demand 需求大；meet the demand 满足需求',
    'deny': 'deny doing 否认做过；deny sb sth 拒绝给予',
    'depend': 'depend on 依靠；取决于；that depends 视情况而定',
    'deprive': 'deprive sb of sth 剥夺某人某物',
    'derive': 'derive from 源自；获得',
    'deserve': 'deserve to do 值得做；deserve attention 值得关注',
    'design': 'be designed for 为…设计；by design 故意地',
    'desire': 'have a desire for 渴望；desire to do 渴望做',
    'despite': 'despite the fact that 尽管；despite of（误用，应为in spite of）',
    'determine': 'be determined to do 决心做；determine on 决定',
    'develop': 'develop an interest in 培养对…的兴趣；develop into 发展成',
    'devote': 'devote oneself to 献身于；be devoted to 致力于；深爱',
    'die': 'die of/from 死于；die out 灭绝；die down 逐渐消失',
    'differ': 'differ from 与…不同；differ in 在…上不同',
    'difficult': 'have difficulty (in) doing 做…有困难',
    'direct': 'direct at 针对；direct sb to do 指导某人做',
    'disagree': 'disagree with 不同意；disagree on 在…上意见不合',
    'disappear': 'disappear from 从…消失',
    'disappoint': 'be disappointed at/with 对…失望；to one\'s disappointment 令某人失望的是',
    'discover': 'discover that 发现；be discovered to be 被发现是',
    'discuss': 'discuss sth with sb 与某人讨论；discuss doing 讨论做',
    'dismiss': 'dismiss sb from 解雇；dismiss the idea 摒弃想法',
    'display': 'on display 展出；display a talent for 展现…天赋',
    'distinguish': 'distinguish A from B 区分；distinguish between 区分',
    'distribute': 'distribute to 分发给；be distributed over 分布于',
    'disturb': 'disturb the peace 扰乱治安；be disturbed by 被…打扰',
    'divide': 'divide into 分成；divide A from B 把A与B分开',
    'do': 'do away with 废除；do without 没有…也行；do sb a favour 帮某人忙',
    'double': 'double as 兼作；double up 弯腰；加倍',
    'drag': 'drag on 拖延；drag away 拖走',
    'draw': 'draw a conclusion 得出结论；draw attention to 吸引注意；draw up 起草；draw near 接近',
    'dream': 'dream of/about 梦想；dream come true 梦想成真',
    'dress': 'dress up 打扮；be dressed in 穿着；dress sb 给某人穿衣',
    'drink': 'drink to 为…干杯；drink up 喝完',
    'drive': 'drive sb crazy 使某人发疯；drive away 驶离；赶走',
    'drop': 'drop out 退出；drop by 顺便拜访；drop in 顺便来访；drop off 减少；睡着',
    'due': 'due to 由于；be due to do 预期做；in due course 适时',
    'earn': 'earn a living 谋生；earn money 赚钱',
    'eat': 'eat up 吃光；eat out 外出就餐',
    'effect': 'have an effect on 对…有影响；in effect 实际上；take effect 生效',
    'effort': 'make an effort to do 努力做；spare no effort 不遗余力',
    'elect': 'elect sb as 选举某人为；elect to do 选择做',
    'eliminate': 'eliminate the need for 消除…的需要；be eliminated from 被淘汰',
    'emerge': 'emerge from 从…出现；emerge as 作为…出现',
    'emphasize': 'emphasize the importance of 强调…的重要性',
    'employ': 'be employed in 从事；employ sb as 雇用某人为',
    'enable': 'enable sb to do 使某人能够做',
    'encounter': 'encounter difficulties 遇到困难；encounter with 遭遇',
    'encourage': 'encourage sb to do 鼓励某人做',
    'end': 'end up 最终成为；end in 以…告终；put an end to 结束',
    'endure': 'endure hardship 忍受艰难；endure for 持续',
    'engage': 'engage in 从事；be engaged to 与…订婚；be engaged in 忙于',
    'enhance': 'enhance the quality of 提高…的质量',
    'enjoy': 'enjoy doing 喜欢做；enjoy oneself 玩得开心',
    'enlarge': 'enlarge on/upon 详述；enlarge a photo 放大照片',
    'ensure': 'ensure that 确保；ensure sb sth 保证某人得到',
    'enter': 'enter for 报名参加；enter into 开始；进入',
    'entitle': 'be entitled to 有权得到；entitle sb to 使某人有权',
    'equip': 'be equipped with 配备有；equip sb with 为某人配备',
    'escape': 'escape from 逃离；escape doing 避免做；narrow escape 死里逃生',
    'establish': 'establish a relationship 建立关系；be established in 成立于',
    'estimate': 'It is estimated that 据估计；estimate at 估计为',
    'evaluate': 'evaluate the performance 评估表现',
    'even': 'even if/though 即使；even so 即便如此',
    'eventually': 'eventually 最终（等于in the end）',
    'examine': 'examine sth carefully 仔细检查',
    'example': 'for example 例如；set an example to 为…树立榜样',
    'exceed': 'exceed expectations 超出预期',
    'except': 'except for 除了；except that 除了…之外',
    'exchange': 'exchange A for B 用A换B；in exchange for 交换',
    'exclude': 'exclude sb from 把某人排除在外',
    'excuse': 'excuse sb for 原谅某人；make an excuse 找借口',
    'exercise': 'exercise control over 控制；take exercise 锻炼',
    'exhibit': 'on exhibit 展出；exhibit a tendency to 表现出…倾向',
    'exist': 'exist on 靠…生存；exist as 以…形式存在',
    'expand': 'expand into 扩展为；expand on 详述',
    'expect': 'expect to do 预计做；be expected to 被期望；expect sb to do 期待某人做',
    'experience': 'have experience in 有…经验；experience in doing 在做…方面的经验',
    'experiment': 'experiment with 用…做实验；experiment on 在…上做实验',
    'explain': 'explain sth to sb 向某人解释；explain that 解释说',
    'explore': 'explore the possibility 探索可能性',
    'expose': 'expose A to B 使A暴露于B；be exposed to 接触到',
    'express': 'express one\'s thanks 表达感谢；express oneself 表达自己',
    'extend': 'extend to 延伸到；extend a deadline 延长期限',
    'extent': 'to some extent 在某种程度上；to what extent 到什么程度',
    'face': 'be faced with 面临；face to face 面对面；face up to 勇敢面对',
    'facilitate': 'facilitate communication 促进交流',
    'factor': 'a key factor in …的关键因素',
    'fail': 'fail to do 未能做；fail in 在…失败；without fail 必定',
    'fall': 'fall apart 崩溃；fall behind 落后；fall for 爱上；上当；fall out 争吵；fall through 落空',
    'familiar': 'be familiar with 熟悉某物；be familiar to 为某人所熟知',
    'famous': 'be famous for 因…著名；be famous as 作为…著名',
    'fascinate': 'be fascinated by 被…迷住',
    'fashion': 'in fashion 流行；out of fashion 过时',
    'fasten': 'fasten A to B 把A系在B上；fasten one\'s seatbelt 系安全带',
    'favor': 'in favor of 支持；do sb a favor 帮某人忙',
    'fear': 'for fear of 唯恐；in fear of 害怕；fear that 担心',
    'feature': 'feature in 在…中起重要作用',
    'feed': 'feed on 以…为食；be fed up with 厌烦',
    'feel': 'feel like 想要；feel free to 随意做；feel for 同情',
    'figure': 'figure out 弄清楚；figure in 算入；figure on 指望',
    'fill': 'fill in 填写；fill out 填充；be filled with 充满',
    'find': 'find out 查明；find one\'s way 找到路',
    'finish': 'finish doing 做完；finish up 完成；结束',
    'fit': 'fit in 适应；fit into 适合；be fit for 胜任',
    'fix': 'fix on 确定；fix up 安排；修理；fix one\'s eyes on 盯着',
    'focus': 'focus on 专注于；focus one\'s attention on 把注意力集中于',
    'follow': 'follow up 跟进；follow suit 照着做；follow the rules 遵守规则',
    'forbid': 'forbid sb to do 禁止某人做；forbid doing 禁止做',
    'force': 'force sb to do 强迫某人做；force A into B 把A压入B；by force 用武力',
    'forget': 'forget to do 忘记去做；forget doing 忘记做过',
    'form': 'form a habit 养成习惯；in the form of 以…形式',
    'fortunate': 'be fortunate to do 有幸做；it is fortunate that 幸运的是',
    'forward': 'look forward to 期待；put forward 提出',
    'free': 'set sb free 释放某人；free from 不受…影响；for free 免费',
    'friends': 'make friends with 与…交朋友；be friends with 与…是朋友',
    'frustrate': 'be frustrated at/with 对…感到沮丧',
    'function': 'function as 充当；function well 运转良好',
    'gain': 'gain from 从…获益；gain access to 得以进入；gain weight 增重',
    'general': 'in general 通常；generally speaking 一般来说',
    'generate': 'generate income 创造收入；generate interest 引起兴趣',
    'get': 'get along with 与…相处；get away with 逃脱惩罚；get down to 开始认真做；get over 克服；get through 通过；完成；get used to 习惯于',
    'give': 'give up 放弃；give in 屈服；give away 赠送；泄露；give off 发出；give rise to 引起；give sb a hand 帮某人忙',
    'glance': 'glance at 瞥一眼；at a glance 一眼就',
    'goal': 'achieve one\'s goal 实现目标；set a goal 设定目标',
    'go': 'go through 经历；仔细检查；go over 复习；go in for 从事；爱好；go by 经过；遵循；go without 没有…也行',
    'govern': 'govern the country 治理国家；be governed by 受…支配',
    'grasp': 'grasp the meaning 理解含义；grasp at 试图抓住',
    'grateful': 'be grateful to sb for sth 因某事感激某人',
    'great': 'a great deal of 大量；a great many 许多',
    'grow': 'grow up 长大；grow into 长成；grow out of 由…产生；grow accustomed to 逐渐习惯',
    'guarantee': 'guarantee that 保证；under guarantee 在保修期内',
    'guard': 'guard against 防范；on guard 警惕',
    'guess': 'guess at 猜测；take a guess 猜一猜',
    'handle': 'handle with care 小心轻放；handle a problem 处理问题',
    'hang': 'hang on 坚持；hang out 闲逛；hang up 挂断',
    'happen': 'happen to 发生在…身上；it happens that 碰巧',
    'hardly': 'hardly…when 一…就；hardly ever 几乎从不',
    'harm': 'do harm to 对…有害；be harmful to 对…有害',
    'hate': 'hate to do 不愿做；hate doing 讨厌做',
    'have': 'have to 不得不；have sb do 让某人做；have sth done 让某事被做；have access to 有权使用',
    'head': 'head for 前往；head towards 朝…方向',
    'hear': 'hear from 收到…来信；hear of/about 听说；hear sb doing 听见某人正在做',
    'heart': 'by heart 背诵；lose heart 灰心；heart and soul 全心全意',
    'help': 'help sb with sth 帮助某人；help oneself to 随便吃；can\'t help doing 忍不住做',
    'hesitate': 'hesitate to do 犹豫做；hesitate about 对…犹豫',
    'hide': 'hide from 躲避；hide away 藏起来',
    'highly': 'speak highly of 高度评价；think highly of 看重',
    'hold': 'hold on 坚持；别挂断；hold up 举起；阻挡；hold a meeting 举行会议；hold one\'s breath 屏住呼吸',
    'hope': 'hope for 希望得到；in the hope of 抱着…的希望',
    'host': 'host a party 举办聚会；a host of 许多',
    'house': 'house a family 容纳一家人',
    'however': 'however hard 无论多么困难',
    'hurry': 'hurry up 快点；in a hurry 匆忙',
    'identify': 'identify with 认同；identify A as B 确认A为B',
    'ignore': 'ignore the fact that 忽视…的事实',
    'illustrate': 'illustrate the point 说明观点；be illustrated by 用…说明',
    'imagine': 'imagine doing 想象做；imagine that 想象',
    'imply': 'imply that 暗示；be implied in 隐含于',
    'importance': 'attach importance to 重视；of great importance 非常重要',
    'impress': 'impress sb with sth 用某物给某人留下印象；be impressed by 被…打动',
    'improve': 'improve on/upon 改进；improve efficiency 提高效率',
    'include': 'including 包括；be included in 被包含在',
    'increase': 'increase by 增加了；increase to 增加到；an increase in …的增长',
    'indicate': 'indicate that 表明；as the chart indicates 如图所示',
    'individual': 'individual difference 个体差异',
    'industry': 'the tourism industry 旅游业',
    'influence': 'have an influence on 对…有影响；be influenced by 受…影响',
    'inform': 'inform sb of sth 通知某人某事；be informed that 被告知',
    'insist': 'insist on/upon 坚持；insist that 坚决主张',
    'inspect': 'inspect sth closely 仔细检查',
    'inspire': 'inspire sb to do 激励某人做；be inspired by 受…启发',
    'instance': 'for instance 例如；in this instance 在这种情况下',
    'instead': 'instead of 代替；而不是',
    'instruct': 'instruct sb to do 指示某人做；instruct sb in 教某人',
    'insure': 'insure against 投保…险',
    'integrate': 'integrate A into B 把A融入B；integrate with 与…结合',
    'intend': 'be intended for 为…而设计；intend to do 打算做',
    'interest': 'be interested in 对…感兴趣；have an interest in 对…有兴趣；in the interest of 为了…利益',
    'interfere': 'interfere with 干扰；interfere in 干涉',
    'interpret': 'interpret A as B 把A理解为B；interpret for 为…口译',
    'interview': 'have an interview with 面试；interview sb for 为…面试某人',
    'introduce': 'introduce A to B 把A介绍给B；introduce a bill 提出议案',
    'invent': 'invent a story 编故事；be invented by 被…发明',
    'invest': 'invest in 投资于；invest sth in 把…投入',
    'invite': 'invite sb to 邀请某人参加；invite sb to do 邀请某人做',
    'involve': 'be involved in 参与；卷入；involve doing 涉及做',
    'isolate': 'isolate A from B 把A与B隔离；be isolated from 与…隔绝',
    'issue': 'issue a statement 发表声明；the issue of …的问题',
    'join': 'join in 参加；join hands with 与…携手；join the army 参军',
    'judge': 'judge by/from 根据…判断；judging from 从…来看',
    'keep': 'keep on 继续；keep up 保持；keep up with 跟上；keep away from 远离；keep in mind 记住；keep an eye on 留意',
    'key': 'the key to …的钥匙/答案/关键；key factor 关键因素',
    'kill': 'kill time 消磨时间；kill two birds with one stone 一箭双雕',
    'kind': 'be kind to 对…友好；a kind of 一种；kind of 有点儿',
    'knock': 'knock at/on 敲；knock down 撞倒；knock out 击倒',
    'know': 'know about 了解；be known as 作为…而著名；be known for 因…著名；get to know 逐渐认识',
    'lack': 'lack of 缺乏；be lacking in 缺少',
    'last': 'last for 持续；at last 最后；last but not least 最后但同样重要',
    'launch': 'launch a campaign 发起运动；launch into 开始从事',
    'lead': 'lead to 导致；lead a life 过着…生活；take the lead 带头',
    'learn': 'learn about 了解；learn from 向…学习；learn by heart 记住',
    'leave': 'leave for 动身去；leave out 遗漏；leave behind 留下；leave alone 不管',
    'lend': 'lend sb sth 借给某人某物；lend itself to 有助于',
    'let': 'let alone 更不用说；let down 使失望；let off 放过；let out 放出',
    'lie': 'lie in 在于；lie down 躺下；lie to sb 对某人撒谎',
    'limit': 'limit A to B 把A限制在B；set a limit on 对…设限；without limit 无限制地',
    'listen': 'listen to 听；listen for 留神听；listen in 偷听',
    'little': 'a little 一点儿；little by little 逐渐',
    'live': 'live on 靠…生活；live up to 符合；不辜负；live with 忍受；live a life 过着…生活',
    'load': 'load A with B 用B装载A；be loaded with 装满',
    'locate': 'be located in 位于；locate the source 找到源头',
    'lock': 'lock up 锁起来；lock in 锁在里面',
    'long': 'long for 渴望；before long 不久；in the long run 从长远看',
    'look': 'look at 看；look for 寻找；look after 照顾；look into 调查；look forward to 期待；look up 查阅；抬头看；look down on 看不起；look out 小心；look like 看起来像',
    'lose': 'lose heart 灰心；lose sight of 看不见；lose touch with 失去联系；lose one\'s way 迷路',
    'lot': 'a lot of 许多；lots of 大量',
    'maintain': 'maintain a balance 保持平衡；maintain that 坚持认为',
    'major': 'major in 主修；the majority of 大多数',
    'make': 'make up 组成；编造；化妆；make up for 弥补；make out 辨认出；make sure 确保；make a difference 起作用；make sense 有道理；be made of/from 由…制成',
    'manage': 'manage to do 设法做成；manage a company 管理公司',
    'manner': 'in a manner 以一种方式；good manners 有礼貌',
    'mass': 'a mass of 大量；mass media 大众媒体',
    'master': 'master a skill 掌握技能；master the art of 掌握…的艺术',
    'match': 'match A with B 使A与B相匹配；be a match for 是…的对手',
    'matter': 'It doesn\'t matter 没关系；what matters is 重要的是；as a matter of fact 事实上',
    'mean': 'mean to do 打算做；mean doing 意味着做；be meant for 为…而准备',
    'measure': 'take measures to do 采取措施做；measure up to 符合',
    'meet': 'meet the needs of 满足…的需要；meet with 遭遇；会面',
    'mention': 'mention that 提到；not to mention 更不用说',
    'mind': 'make up one\'s mind 下定决心；keep in mind 记住；never mind 没关系；change one\'s mind 改变主意',
    'minute': 'in a minute 马上；the minute 一…就',
    'miss': 'miss doing 错过做；miss out on 错过机会',
    'mix': 'mix A with B 把A与B混合；be mixed up 混淆',
    'model': 'model on/after 以…为榜样',
    'moment': 'at the moment 此刻；for the moment 暂时；the moment 一…就',
    'mount': 'mount a campaign 发起运动；mount up 增加',
    'move': 'move to 搬到；be moved by 被…感动；move on 继续前进',
    'much': 'much too 太；as much as 多达',
    'multiple': 'multiple choice 选择题',
    'narrow': 'narrow down 缩小范围；a narrow escape 死里逃生',
    'nature': 'by nature 天生；in nature 在自然界；human nature 人性',
    'need': 'need to do 需要做；in need of 需要；needless to say 不用说',
    'neglect': 'neglect one\'s duty 玩忽职守',
    'neither': 'neither…nor 既不…也不',
    'never': 'never before 以前从未；never mind 没关系',
    'night': 'all night long 整夜',
    'none': 'none of 没有一个；none the less 仍然',
    'normally': 'normally speaking 通常来说',
    'note': 'take notes 记笔记；note down 记下；of note 重要的',
    'nothing': 'nothing but 只不过；have nothing to do with 与…无关',
    'notice': 'take notice of 注意；notice sb do 注意到某人做了',
    'number': 'a number of 许多；the number of …的数量',
    'obey': 'obey the law 遵守法律；obey orders 服从命令',
    'object': 'object to 反对；the object of …的目的',
    'observe': 'observe the rules 遵守规则；observe sb doing 观察某人正在做',
    'obtain': 'obtain a degree 获得学位；obtain permission 获得许可',
    'obvious': 'it is obvious that 显然；be obvious to 对…显而易见',
    'occur': 'occur to sb 想到；it occurred to me that 我突然想到',
    'offer': 'offer sb sth 提供某人某物；offer to do 主动提出做',
    'often': 'more often than not 往往',
    'operate': 'operate on 给…做手术；operate a machine 操作机器',
    'opportunity': 'have an opportunity to do 有机会做；take the opportunity 抓住机会',
    'oppose': 'be opposed to 反对；oppose doing 反对做',
    'option': 'have no option but to do 别无选择只能做',
    'order': 'in order to 为了；in order that 以便；out of order 出故障；秩序混乱；place an order 下单',
    'organize': 'organize an event 组织活动',
    'origin': 'originate from 起源于；by origin 出身',
    'other': 'each other 互相；other than 除了；the other 另一个',
    'ought': 'ought to 应该',
    'outcome': 'the outcome of …的结果',
    'output': 'output of …的产量',
    'overcome': 'overcome difficulties 克服困难；be overcome with 被…压倒',
    'owe': 'owe A to B 把A归功于B；owing to 由于',
    'own': 'on one\'s own 独自；own up to 坦白',
    'participate': 'participate in 参加',
    'particular': 'be particular about 对…讲究；in particular 尤其',
    'pass': 'pass by 经过；pass away 去世；pass on 传递；pass through 穿过；pass the exam 通过考试',
    'pay': 'pay for 为…付款；pay attention to 注意；pay off 还清；取得成功；pay back 偿还',
    'persist': 'persist in 坚持；persist with 继续从事',
    'persuade': 'persuade sb to do 说服某人做；persuade sb of sth 使某人相信',
    'pick': 'pick up 捡起；接人；学会；pick out 挑选出；pick on 挑剔；找茬',
    'place': 'take place 发生；in place of 代替；out of place 不合适；in the first place 首先',
    'plan': 'plan to do 计划做；plan for 为…做计划；make a plan 制定计划',
    'play': 'play a role in 在…中起作用；play with 玩弄；play a part 扮演角色',
    'point': 'point out 指出；point at/to 指向；the point of …的要点；come to the point 说到正题',
    'polish': 'polish up 润色；polish one\'s English 提高英语',
    'popular': 'be popular with 受…欢迎；popular among 在…中流行',
    'position': 'in a position to do 能够做；take a position 表明立场',
    'possible': 'as…as possible 尽可能；if possible 如果可能',
    'postpone': 'postpone doing 推迟做；postpone sth until 把…推迟到',
    'potential': 'potential risk 潜在风险；have the potential to do 有可能做',
    'pour': 'pour into 涌入；pour out 倾诉；pour down 倾泻而下',
    'practice': 'practice doing 练习做；put into practice 付诸实践',
    'pray': 'pray for 祈祷；pray that 祈求',
    'prefer': 'prefer A to B 喜欢A胜过B；prefer to do 宁愿做',
    'prepare': 'prepare for 为…做准备；be prepared for 为…做好准备；prepare sth 准备某物',
    'present': 'be present at 出席；present sb with sth 赠送某人某物；at present 目前',
    'preserve': 'preserve from 保护…免受；preserve the environment 保护环境',
    'press': 'press for 敦促；press on 继续前进；press sb to do 催促某人做',
    'previous': 'previous to 在…之前；previous experience 以往经验',
    'price': 'at a price 付出代价；at any price 不惜任何代价',
    'priority': 'give priority to 优先考虑；top priority 首要任务',
    'proceed': 'proceed with 继续进行；proceed to do 接着做',
    'process': 'in the process of 在…过程中',
    'produce': 'produce results 产生结果；be produced by 由…生产',
    'professional': 'professional attitude 专业态度',
    'profitable': 'profitable business 盈利的生意',
    'progress': 'make progress 取得进步；in progress 在进行中',
    'prohibit': 'prohibit sb from doing 禁止某人做',
    'project': 'a project on 关于…的项目；project onto 投射到',
    'promise': 'make a promise 许诺；promise to do 承诺做；keep a promise 守约',
    'promote': 'promote growth 促进增长；be promoted to 被提升为',
    'prompt': 'prompt sb to do 促使某人做；prompt reply 及时回复',
    'proof': 'proof of …的证据；bear proof of 证明',
    'proper': 'properly speaking 正确地说；be proper for 适合于',
    'propose': 'propose that 提议；propose to do 打算做；propose a toast 提议干杯',
    'protect': 'protect A from B 保护A免受B；protect against 防范',
    'prove': 'prove to be 证明是；prove that 证明；prove oneself 证明自己',
    'provide': 'provide sb with sth 为某人提供某物；provide for 供养；provide against 预防',
    'public': 'in public 公开地；the public 公众',
    'publish': 'publish a paper 发表论文；be published in 刊登于',
    'pursue': 'pursue a career 追求事业；pursue one\'s goal 追求目标',
    'put': 'put off 推迟；put up with 忍受；put up 张贴；搭建；put out 熄灭；put down 放下；镇压；put on 穿上；上演；put forward 提出；put into practice 付诸实践',
    'qualify': 'be qualified for 胜任；qualify as 取得…资格',
    'quality': 'quality of life 生活质量；high quality 高质量',
    'quantity': 'a quantity of 一些；in quantity 大量',
    'quarrel': 'quarrel with sb about sth 因某事与某人争吵',
    'question': 'out of the question 不可能；beyond question 毫无疑问；question the truth 质疑真实性',
    'quick': 'quick at 善于；be quick to do 迅速做',
    'quiet': 'keep quiet 保持安静；quiet down 平静下来',
    'quit': 'quit doing 停止做；quit school 辍学',
    'quote': 'quote from 引自；in quotes 在引号中',
    'raise': 'raise funds 筹款；raise a question 提出问题；raise one\'s hand 举手；raise children 抚养孩子',
    'range': 'range from A to B 从A到B不等；in the range of 在…范围内',
    'rank': 'rank as 列为；rank among 跻身于',
    'rare': 'rarely ever 很少；it is rare that 很少见',
    'rate': 'at a rate of 以…的速度；rate A as B 把A评为B',
    'rather': 'rather than 而不是；would rather 宁愿',
    'reach': 'reach a conclusion 得出结论；reach out 伸出；reach an agreement 达成协议',
    'read': 'read out 大声读；read through 通读；read between the lines 领会言外之意',
    'realize': 'realize one\'s dream 实现梦想；realize that 意识到',
    'reason': 'the reason for …的原因；reason with sb 与某人讲道理；reason out 推断出',
    'recall': 'recall doing 回忆起做过；recall from 从…召回',
    'receive': 'receive a letter 收到信；be received into 被接纳为',
    'recognize': 'be recognized as 被公认为；recognize that 认识到',
    'recommend': 'recommend that 建议；recommend sb for 推荐某人；recommend doing 建议做',
    'record': 'keep a record of 记录；break a record 打破纪录；set a record 创造纪录',
    'recover': 'recover from 从…恢复；recover one\'s health 恢复健康',
    'reduce': 'reduce A to B 把A减少到B；reduce by 减少了；reduce the risk 降低风险',
    'refer': 'refer to 提到；参考；指的是；refer A to B 把A提交给B',
    'reflect': 'reflect on/upon 反思；reflect the fact that 反映…的事实',
    'reform': 'reform the system 改革体制',
    'regard': 'regard A as B 把A视为B；in regard to 关于；as regards 关于',
    'region': 'in the region of 在…左右',
    'register': 'register for 注册；register with 向…登记',
    'regret': 'regret doing 后悔做过；regret to say 遗憾地说',
    'regular': 'regular exercise 定期锻炼；regular customer 常客',
    'relate': 'relate to 与…有关；理解；relate A to B 把A与B联系起来',
    'relax': 'relax one\'s mind 放松心情',
    'release': 'release from 从…释放；release a statement 发布声明',
    'relevant': 'be relevant to 与…相关',
    'reliable': 'a reliable source 可靠的来源',
    'relief': 'to one\'s relief 令某人欣慰的是；relief from 减轻',
    'relieve': 'relieve sb of sth 解除某人某事；relieve stress 缓解压力',
    'rely': 'rely on/upon 依靠；依赖',
    'remain': 'remain silent 保持沉默；remain in 留在；it remains to be seen 尚待分晓',
    'remember': 'remember to do 记得去做；remember doing 记得做过',
    'remind': 'remind sb of sth 使某人想起；remind sb to do 提醒某人做',
    'remove': 'remove A from B 把A从B移除；be removed from 被免职',
    'repair': 'under repair 在修理中；repair a mistake 弥补错误',
    'repeat': 'repeat after 跟着读；on repeat 重复播放',
    'replace': 'replace A with B 用B替换A；be replaced by 被…取代',
    'reply': 'reply to 回答；in reply to 为回复',
    'report': 'report on 报道；report to 向…汇报；it is reported that 据报道',
    'represent': 'represent the interests of 代表…的利益；be representative of 代表',
    'request': 'at the request of 应…的要求；request that 请求',
    'require': 'require sb to do 要求某人做；be required to 被要求；require doing 需要被做',
    'research': 'research into/on 研究；conduct research 进行研究',
    'reserve': 'reserve a seat 预订座位；in reserve 备用的',
    'resist': 'resist the temptation 抵制诱惑；can\'t resist doing 忍不住做',
    'resolve': 'resolve to do 决心做；resolve a problem 解决问题',
    'respect': 'show respect for 尊重；with respect to 关于',
    'respond': 'respond to 回应；对…作出反应',
    'responsible': 'be responsible for 对…负责；a responsible person 负责任的人',
    'rest': 'rest on 依赖于；rest with 取决于；take a rest 休息',
    'restore': 'restore order 恢复秩序；restore confidence 恢复信心',
    'restrict': 'restrict A to B 把A限制在B；be restricted to 局限于',
    'result': 'result in 导致；result from 由…引起；as a result 结果；as a result of 由于',
    'retain': 'retain control 保持控制；retain one\'s position 保留职位',
    'retire': 'retire from 从…退休；retire to 退隐到',
    'return': 'return to 返回；in return 作为回报；return a favour 还人情',
    'reveal': 'reveal that 透露；reveal a secret 泄露秘密',
    'review': 'review the lesson 复习功课；book review 书评',
    'revise': 'revise the plan 修改计划；revise for 为…复习',
    'reward': 'reward sb for 因…奖励某人；as a reward for 作为…的奖励',
    'rid': 'get rid of 摆脱；rid A of B 使A摆脱B',
    'rise': 'rise to 上升到；rise from 从…升起；give rise to 引起',
    'risk': 'at risk 处于危险中；take a risk 冒险；risk doing 冒险做',
    'rival': 'a rival to …的竞争对手；rival in 在…上匹敌',
    'rob': 'rob sb of sth 抢劫某人某物',
    'role': 'play a role in 在…中扮演角色/起作用',
    'rule': 'follow the rules 遵守规则；as a rule 通常；rule out 排除',
    'run': 'run out of 用完；run into 撞上；偶遇；run for 竞选；run a company 经营公司；in the long run 从长远看',
    'rush': 'rush into 仓促做；rush hour 高峰时间；in a rush 匆忙',
    'sacrifice': 'sacrifice A for B 为B牺牲A；make a sacrifice 作出牺牲',
    'save': 'save up 攒钱；save from 拯救…免于；save one\'s life 救命',
    'say': 'say hello to 向…问好；that is to say 也就是说；needless to say 不用说',
    'scale': 'on a large scale 大规模地；scale up 扩大规模',
    'scarce': 'scarce resources 稀缺资源',
    'schedule': 'on schedule 按时；behind schedule 落后于计划；ahead of schedule 提前',
    'scheme': 'a scheme to do 做…的方案；scheme for 策划',
    'school': 'school of thought 学派；at school 在学校',
    'scope': 'beyond the scope of 超出…的范围；within the scope of 在…范围内',
    'score': 'score a goal 进球；score points 得分',
    'scratch': 'start from scratch 从零开始；scratch the surface 浅尝辄止',
    'search': 'search for 寻找；search A for B 在A中搜查B',
    'season': 'in season 当季；out of season 过季',
    'seat': 'take a seat 坐下；be seated 坐着',
    'second': 'second to none 首屈一指；second guess 猜测',
    'secret': 'keep a secret 保守秘密；in secret 秘密地',
    'section': 'a section of 一部分',
    'secure': 'secure a job 找到工作；feel secure about 对…感到安心',
    'seek': 'seek to do 试图做；seek advice 征求意见；seek out 找出',
    'seem': 'it seems that 似乎；seem to be 似乎是',
    'seize': 'seize the opportunity 抓住机会；seize on 抓住利用',
    'select': 'select A from B 从B中挑选A',
    'sell': 'sell out 售罄；sell well 畅销',
    'send': 'send for 派人去请；send out 发出；send off 寄出；送别',
    'sense': 'make sense 讲得通；sense of responsibility 责任感；in a sense 在某种意义上',
    'separate': 'separate A from B 把A与B分开；separate into 分成',
    'series': 'a series of 一系列',
    'serious': 'be serious about 对…认真；serious consequences 严重后果',
    'serve': 'serve as 充当；serve the people 为人民服务；serve a purpose 达到目的',
    'service': 'in service 在使用中；public service 公共服务',
    'set': 'set up 建立；set out 出发；着手；set off 出发；引爆；set about 开始做；set aside 留出；set back 推迟；set an example 树立榜样',
    'settle': 'settle down 定居；平静下来；settle on 决定；settle a dispute 解决争端',
    'share': 'share A with B 与B分享A；share in 分担',
    'sharp': 'sharp turn 急转弯；be sharp at 善于',
    'short': 'in short 简而言之；short of 缺少；shortly after 不久之后',
    'should': 'should have done 本应该做',
    'shower': 'take a shower 洗澡',
    'shut': 'shut up 闭嘴；关上；shut down 关闭；shut out 排除',
    'sick': 'be sick of 厌烦；sick leave 病假',
    'side': 'side by side 并肩；take sides 偏袒；on the side of 站在…一边',
    'sign': 'sign up for 报名参加；sign in 签到；sign out 签退；a sign of …的迹象',
    'significant': 'a significant increase 显著增长；be significant for 对…有意义',
    'similar': 'be similar to 与…相似；similar in 在…上相似',
    'simple': 'simple life 简朴的生活；in simple terms 简单地说',
    'since': 'ever since 自从；since then 从那时起',
    'sincere': 'sincere apologies 诚挚的歉意',
    'situation': 'in a situation where 处于…的境地',
    'skill': 'skill at/in 在…方面的技能；master a skill 掌握技能',
    'sleep': 'sleep through 睡过头；fall asleep 入睡；get to sleep 入睡',
    'slow': 'slow down 减速；be slow at 在…上迟钝',
    'small': 'small talk 闲聊；in a small way 小规模地',
    'smile': 'smile at 对…微笑',
    'smooth': 'smooth out 消除；smooth the way 铺平道路',
    'snap': 'snap out of 突然摆脱',
    'solve': 'solve a problem 解决问题',
    'sorry': 'be sorry for 为…感到抱歉；feel sorry for 同情',
    'sort': 'sort out 整理；解决；a sort of 某种；sort of 有点儿',
    'soul': 'heart and soul 全心全意',
    'sound': 'sound like 听起来像；sound asleep 熟睡',
    'source': 'source of …的来源',
    'space': 'in space 在太空；outer space 外层空间',
    'speak': 'speak of 谈到；speak out 大胆说出；speak up 大声说；speak highly of 高度评价',
    'special': 'special attention 特别关注；be special to 对…特别',
    'specific': 'be specific about 对…明确；specific to 特定于',
    'speech': 'make a speech 发表演讲',
    'speed': 'at a speed of 以…的速度；speed up 加速；at full speed 全速',
    'spend': 'spend time on 在…上花时间；spend time doing 花时间做；spend money on 在…上花钱',
    'spirit': 'in high spirits 情绪高涨；team spirit 团队精神',
    'spot': 'on the spot 当场；spot a mistake 发现错误',
    'spread': 'spread out 展开；蔓延；spread to 传播到',
    'stand': 'stand for 代表；忍受；stand out 突出；stand up 站起来；stand by 支持；袖手旁观；stand against 反对',
    'start': 'start with 以…开始；start out 出发；着手；start doing/to do 开始做',
    'state': 'state that 声明；in a state of 处于…状态',
    'stay': 'stay up 熬夜；stay away from 远离；stay in 待在家里',
    'step': 'take steps to do 采取措施做；step by step 逐步；step in 介入；step up 增加；提升',
    'stick': 'stick to 坚持；stick out 伸出；显眼；be stuck in 陷入',
    'still': 'still less 更不用说；keep still 保持不动',
    'stock': 'in stock 有货；out of stock 缺货',
    'stop': 'stop doing 停止做；stop to do 停下来去做；stop sb from doing 阻止某人做',
    'store': 'in store for 为…准备着；store up 储存',
    'straight': 'straight away 立即；go straight 直走',
    'strange': 'be strange to 对…陌生；strange enough 够奇怪',
    'strategy': 'a strategy for 针对…的策略',
    'strength': 'strength of will 意志力；in strength 在人数上',
    'stress': 'stress on 强调；under stress 在压力下；relieve stress 缓解压力',
    'stretch': 'stretch out 伸展；a stretch of 一段',
    'strike': 'strike a balance 取得平衡；be struck by 被…打动；go on strike 罢工',
    'struggle': 'struggle to do 努力做；struggle with 与…斗争',
    'study': 'study hard 努力学习；a study of 对…的研究',
    'stuff': 'stuff A with B 用B塞满A',
    'subject': 'be subject to 易受…影响；subject A to B 使A遭受B',
    'submit': 'submit to 服从；submit a report 提交报告',
    'succeed': 'succeed in doing 成功做；succeed to 继承',
    'such': 'such as 例如；such…that 如此…以至于',
    'suffer': 'suffer from 患有；遭受；suffer losses 遭受损失',
    'suggest': 'suggest doing 建议做；suggest that 表明；建议；it is suggested that 据建议',
    'suit': 'be suited to 适合于；suit one\'s needs 满足某人需要',
    'sum': 'sum up 总结；in sum 总之；a sum of 一笔',
    'superior': 'be superior to 优于；superior quality 优质',
    'supply': 'supply A with B 为A提供B；in short supply 供不应求',
    'support': 'support oneself 自食其力；in support of 支持',
    'suppose': 'be supposed to 应该；suppose that 假设',
    'sure': 'be sure of 确信；make sure 确保；sure enough 果然',
    'surprise': 'to one\'s surprise 令某人惊讶的是；be surprised at 对…惊讶',
    'surround': 'be surrounded by 被…包围',
    'survive': 'survive on 靠…生存；survive the accident 在事故中幸存',
    'suspect': 'suspect sb of 怀疑某人；suspect that 怀疑',
    'sustain': 'sustain damage 蒙受损失；sustain life 维持生命',
    'switch': 'switch on/off 开/关；switch to 切换到；switch A for B 用B换A',
    'symbol': 'a symbol of …的象征',
    'sympathy': 'sympathy for 对…的同情；in sympathy with 同情；赞成',
    'take': 'take part in 参加；take place 发生；take over 接管；take up 开始从事；占据；take off 脱下；起飞；take on 承担；呈现；take advantage of 利用；take care of 照顾；take into account 考虑到；take a risk 冒险',
    'talent': 'talent for 在…方面的天赋',
    'talk': 'talk about 谈论；talk to/with 与…交谈；talk over 商量；talk sb into 说服某人做',
    'target': 'hit the target 达到目标；target audience 目标受众',
    'teach': 'teach sb to do 教某人做；teach oneself 自学',
    'team': 'team up with 与…合作；team spirit 团队精神',
    'tear': 'tear down 拆除；tear up 撕碎；be torn between 在…之间进退两难',
    'technique': 'a technique for 做…的技巧',
    'tell': 'tell A from B 区分A和B；tell the truth 说实话；tell sb to do 告诉某人做',
    'tend': 'tend to 倾向于；易于；tend to sb 照料某人',
    'term': 'in terms of 就…而言；come to terms with 接受；be on good terms with 与…关系好',
    'terrible': 'feel terrible 感觉很糟',
    'thank': 'thank sb for 因…感谢某人；thanks to 多亏',
    'think': 'think about 考虑；think of 想起；认为；think over 仔细考虑；think highly of 高度评价；think twice 三思',
    'thorough': 'a thorough understanding 透彻的理解',
    'though': 'as though 好像；even though 即使',
    'threat': 'a threat to 对…的威胁；pose a threat 构成威胁',
    'thrive': 'thrive on 靠…兴旺',
    'throw': 'throw away 扔掉；throw off 摆脱；throw light on 阐明；throw a party 举办聚会',
    'tight': 'tight schedule 紧凑的日程',
    'time': 'in time 及时；on time 准时；at a time 一次；for the time being 暂时；take one\'s time 慢慢来；ahead of time 提前',
    'tiny': 'a tiny amount 极少量',
    'tip': 'tips for 关于…的建议；on the tip of one\'s tongue 就在嘴边',
    'tired': 'be tired of 厌烦；be tired from 因…而疲劳',
    'toast': 'propose a toast 提议干杯',
    'together': 'together with 和…一起',
    'tolerate': 'tolerate no delay 不容拖延',
    'total': 'in total 总共；a total of 总共',
    'touch': 'keep in touch with 与…保持联系；get in touch with 与…取得联系；lose touch with 与…失去联系；in touch with 接触',
    'tough': 'a tough decision 艰难的决定',
    'toward': 'toward(s) 朝…方向',
    'track': 'keep track of 记录；lose track of 失去线索；on the right track 在正确的轨道上',
    'trade': 'trade A for B 用A换B；trade in 从事…贸易',
    'tradition': 'by tradition 按照传统；a tradition of …的传统',
    'traffic': 'traffic jam 交通堵塞',
    'train': 'train sb to do 训练某人做；by train 乘火车',
    'transfer': 'transfer A to B 把A转移到B；transfer from 从…转来',
    'transform': 'transform A into B 把A变成B',
    'translate': 'translate A into B 把A翻译成B',
    'transport': 'public transport 公共交通',
    'trap': 'be trapped in 被困在；fall into a trap 落入陷阱',
    'travel': 'travel around 四处旅行；travel to 去…旅行',
    'treat': 'treat A as B 把A当作B；treat sb to sth 请某人吃某物；treat a disease 治疗疾病',
    'trend': 'a trend towards …的趋势；follow the trend 跟随潮流',
    'trial': 'trial and error 反复试验；on trial 在试用中；受审',
    'trick': 'play a trick on 捉弄；trick sb into doing 骗某人做',
    'trouble': 'in trouble 有麻烦；have trouble doing 做…有困难；get into trouble 陷入麻烦',
    'true': 'come true 实现；be true of 对…适用；true to 忠于',
    'trust': 'trust in 信任；trust sb with 把…托付给某人',
    'truth': 'tell the truth 说实话；the truth of …的真相',
    'try': 'try to do 努力做；try doing 试着做；try on 试穿；try out 试用；try one\'s best 尽力',
    'turn': 'turn on/off 打开/关闭；turn to 求助于；转向；turn out 结果是；生产；turn up 出现；调高；turn down 拒绝；调低；turn into 变成；in turn 依次；轮流；take turns 轮流',
    'under': 'under control 受控制；under way 在进行中；under consideration 在考虑中',
    'understand': 'understand that 明白；make oneself understood 让别人明白自己',
    'undertake': 'undertake a task 承担任务；undertake to do 承诺做',
    'uniform': 'in uniform 穿着制服',
    'unit': 'a unit of 一个…单位',
    'unite': 'unite with 与…联合；unite against 团结起来反对',
    'universal': 'universal language 通用语言',
    'universe': 'the universe 宇宙',
    'unknown': 'unknown to 不为…所知',
    'unless': 'unless otherwise 除非另有',
    'unlike': 'unlike A 与A不同',
    'until': 'not until 直到…才；until now 到目前为止',
    'up': 'up to 多达；取决于；直到；be up to sb 由某人决定',
    'update': 'update on 更新关于…的信息',
    'upgrade': 'upgrade to 升级到',
    'use': 'make use of 利用；use up 用完；be used to 习惯于；used to 过去常常；in use 在使用中；come into use 开始使用',
    'usual': 'as usual 像往常一样；than usual 比往常',
    'utility': 'public utility 公共设施',
    'vacant': 'a vacant position 空缺职位',
    'vague': 'a vague idea 模糊的想法',
    'valid': 'valid for 对…有效',
    'value': 'value A at B 把A估价为B；be of value 有价值；value for money 物有所值',
    'variety': 'a variety of 各种各样的；variety show 综艺节目',
    'various': 'for various reasons 由于种种原因',
    'vast': 'a vast majority 绝大多数',
    'veil': 'draw a veil over 掩盖',
    'venture': 'venture into 冒险进入；joint venture 合资企业',
    'version': 'a version of …的版本',
    'via': 'via the Internet 通过互联网',
    'victim': 'fall victim to 成为…的受害者',
    'victory': 'win a victory 赢得胜利',
    'view': 'in view of 鉴于；come into view 进入视野；on view 在展出；point of view 观点',
    'violate': 'violate the law 违法',
    'violence': 'use violence 使用暴力',
    'virtual': 'virtual reality 虚拟现实',
    'virtue': 'by virtue of 凭借；a virtue of …的优点',
    'vision': 'a vision for 对…的设想',
    'visual': 'visual aid 直观教具',
    'vital': 'be vital to 对…至关重要；a vital role 至关重要的作用',
    'volunteer': 'volunteer to do 自愿做；volunteer for 自愿参加',
    'vote': 'vote for 投票支持；vote against 投票反对；take a vote 投票',
    'wage': 'wage a campaign 发起运动',
    'wait': 'wait for 等待；wait on 侍候；wait up 熬夜等待；can\'t wait to do 迫不及待做',
    'wake': 'wake up 醒来；wake sb up 叫醒某人',
    'walk': 'walk away 走开；walk out 走出去；罢工；walk of life 行业；阶层',
    'want': 'want to do 想做；want sb to do 想让某人做；for want of 因缺乏',
    'warn': 'warn sb of 警告某人；warn sb not to do 警告某人不要做',
    'waste': 'waste time on 在…上浪费时间；a waste of 浪费…',
    'watch': 'watch out 小心；watch over 看守；watch for 留意',
    'way': 'in this way 用这种方式；by the way 顺便说；make way for 给…让路；in a way 在某种程度上；no way 不行；on the way 在路上',
    'weak': 'be weak in 在…上薄弱；weak point 弱点',
    'wealth': 'wealth of 大量的；a man of wealth 富人',
    'wear': 'wear out 穿破；使疲惫；wear off 逐渐消失；wear a smile 面带微笑',
    'weather': 'under the weather 身体不适',
    'weigh': 'weigh A against B 权衡A和B',
    'weight': 'lose weight 减肥；by weight 按重量；put on weight 增重',
    'welcome': 'be welcome to 可随意…；welcome to 欢迎来到',
    'well': 'as well as 也；和…一样好；well done 做得好；may as well 不妨',
    'west': 'the West 西方',
    'wet': 'wet through 湿透',
    'whether': 'whether…or 是否；无论',
    'while': 'while away 消磨；in a while 过一会儿；once in a while 偶尔',
    'whisper': 'whisper to sb 对某人低语',
    'wide': 'wide range of 广泛的；wide awake 完全清醒',
    'will': 'will power 意志力；at will 随意',
    'win': 'win over 争取；说服；win a prize 获奖',
    'wind': 'wind up 结束；上发条；wind down 逐渐减弱',
    'wipe': 'wipe out 消灭；彻底摧毁；wipe away 擦掉',
    'wish': 'wish sb well 祝某人好运；wish that 希望',
    'with': 'with the development of 随着…的发展',
    'withdraw': 'withdraw from 退出；withdraw money 取款',
    'within': 'within reach 够得着；within one\'s power 在某人能力范围内',
    'without': 'without doubt 毫无疑问；without question 毫无疑问；do without 没有…也行',
    'wonder': 'wonder about 想知道；wonder at 对…感到惊讶；no wonder 难怪',
    'word': 'in other words 换句话说；word for word 逐字地；have a word with 与…谈谈；in a word 总之',
    'work': 'work out 解决；锻炼；work at 从事；work on 致力于；work as 担任；out of work 失业；at work 在工作',
    'world': 'around the world 世界各地；world-class 世界级的',
    'worry': 'worry about 担心；be worried about 为…担忧',
    'worth': 'be worth doing 值得做；be worth it 值得；worth one\'s while 值得花时间',
    'would': 'would rather 宁愿；would like 想要',
    'wound': 'wound up 紧张；兴奋',
    'write': 'write down 写下；write about 写关于；write back 回信',
    'wrong': 'go wrong 出错；be wrong about 弄错；what\'s wrong 怎么了',
    'yield': 'yield to 屈服于；yield results 产生结果',
    'young': 'young at heart 心态年轻',
    'zero': 'zero in on 瞄准；集中于',
}

# ---------------- 工具函数 ----------------

def clean(text):
    """把字段内的换行/制表符替换为安全字符，避免破坏 TAB 分隔格式。"""
    if not text:
        return ''
    text = text.replace('\r\n', '\n').replace('\r', '\n')
    text = text.replace('\\n', ' / ')
    text = text.replace('\n', ' / ')
    text = text.replace('\t', ' ')
    text = text.replace('  ', ' ')
    return text.strip()

def clean_en(text):
    """英文释义清洗：ECDICT 里换行是字面量 \\n。"""
    if not text:
        return ''
    text = text.replace('\\n', ' / ')
    text = text.replace('\r\n', ' / ').replace('\n', ' / ').replace('\r', ' / ')
    text = text.replace('\t', ' ')
    return text.strip()

def extract_phrase(word, definition):
    """从英文释义中提取包含词干的短语（动词+介词），严格白名单过滤。"""
    particles = ('up', 'down', 'out', 'in', 'off', 'on', 'for', 'with', 'to',
                 'at', 'by', 'from', 'into', 'over', 'about', 'away', 'back',
                 'through', 'along', 'around', 'aside', 'apart', 'together')
    pat = re.compile(r'\b([a-z]{2,}(?:\s+(?:' + '|'.join(particles) + r')){1,2})\b', re.I)
    found = []
    for m in pat.finditer(definition or ''):
        p = m.group(1).strip().lower()
        # 短语里必须包含词干（允许词尾变化）
        stem = word[:5].lower()
        words_p = p.split()
        if not any(w.startswith(stem) or stem.startswith(w[:5]) for w in words_p):
            continue
        if len(p) < 5 or len(p) > 30 or p in found:
            continue
        found.append(p)
    return '；'.join(found[:4])

def extract_phrase_from_example(word, example):
    """从真题例句中提取包含目标词的短语片段，作为搭配补充。"""
    if not example:
        return ''
    # 例句是英文句子，尝试取出含目标词的连续短语（词 + 相邻 1-2 个介词/名词）
    m = re.search(r'\b(' + re.escape(word) + r'[a-z]{0,3})\b', example, re.I)
    if not m:
        # 词形变化：去 e 加 ing、双写等简单回溯
        stem = word[:-1] if word.endswith('e') else word
        m = re.search(r'\b(' + re.escape(stem) + r'[a-z]{0,4})\b', example, re.I)
    if not m:
        return ''
    start, end = m.span()
    context = example[max(0, start - 25): min(len(example), end + 30)]
    # 清掉标点，只保留词
    context = re.sub(r'[,.;:!?"\u201c\u201d\u2019\u2018()]', ' ', context)
    words = context.split()
    # 找到目标词位置，取它和前后各1个词构成一个短语
    idx = next((i for i, w in enumerate(words)
                if re.match(r'^' + re.escape(word[:4]), w, re.I)), None)
    if idx is None:
        return ''
    lo = max(0, idx - 1)
    hi = min(len(words), idx + 3)
    frag = ' '.join(words[lo:hi]).strip().lower()
    if len(frag) < 5 or len(frag) > 40:
        return ''
    return frag

def main():
    # 1. 读 ECDICT：音标 + 中文 + 英文释义 + 标签
    entries = OrderedDict()
    with open(ECDICT, encoding='utf-8-sig', newline='') as f:
        for row in csv.DictReader(f):
            word = (row.get('word') or '').strip().lower()
            if not word or not word.isalpha():
                continue
            tags = set((row.get('tag') or '').split())
            exam = tags & EXAM_TAGS
            if not exam:
                continue
            try:
                frq = int(row.get('frq') or '999999')
            except ValueError:
                frq = 999999
            if frq > MAX_FRQ:
                continue
            # 优先保留词频更靠前、释义更全的记录
            phonetic = clean(row.get('phonetic'))
            cn = clean(row.get('translation'))
            en = clean_en(row.get('definition'))
            if not cn:
                continue
            score = (0 if phonetic else 1, 0 if en else 1, frq)
            old = entries.get(word)
            if old and old['score'] <= score:
                continue
            entries[word] = {
                'word': word, 'phonetic': phonetic, 'cn': cn, 'en': en,
                'tags': exam, 'frq': frq, 'score': score,
                'phrase': '', 'example': '', 'example_cn': ''
            }

    # 2. 读 CETVocabulary：真题例句 + 中文翻译，补充音标/中文释义
    with open(CETJSON, encoding='utf-8') as f:
        cet = json.load(f)
    cet_list = list(cet.values())[0] if isinstance(cet, dict) else cet
    for item in cet_list:
        word = str(item.get('单词') or '').strip().lower()
        if not word:
            continue
        e = entries.get(word)
        if e is None:
            e = {
                'word': word, 'phonetic': '', 'cn': '', 'en': '',
                'tags': {'cet4' if not item.get('六级') else 'cet6'},
                'frq': int(item.get('词频') or 999999),
                'score': (1, 1, int(item.get('词频') or 999999)),
                'phrase': '', 'example': '', 'example_cn': ''
            }
            entries[word] = e
        ipa = clean(item.get('英式音标'))
        if ipa and not e['phonetic']:
            e['phonetic'] = ipa
        cn2 = clean(item.get('释义'))
        if cn2 and not e['cn']:
            e['cn'] = cn2
        ex = clean(item.get('例句'))
        excn = clean(item.get('例句翻译'))
        if ex and not e['example']:
            e['example'] = ex
            e['example_cn'] = excn

    # 3. 生成词组搭配：内置短语表优先，其次从英文释义提取。
    #    仅有真实搭配的词才填此字段；无搭配的词留空，界面会隐藏该栏，
    #    避免用例句硬凑出 "n fundamental question are" 之类的伪搭配。
    for word, e in entries.items():
        if word in PHRASES:
            e['phrase'] = PHRASES[word]
        else:
            e['phrase'] = extract_phrase(word, e['en'])

    # 4. 输出到 dictionary.txt，6 列 TAB 分隔
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    lines = []
    for word in sorted(entries.keys()):
        e = entries[word]
        phonetic = e['phonetic'] or '-'
        cn = e['cn'] or '-'
        en = e['en'] or '-'
        phrase = e['phrase'] or '-'
        ex = e['example']
        if ex:
            example = ex + (' 【' + e['example_cn'] + '】' if e['example_cn'] else '')
        else:
            example = '-'
        lines.append('\t'.join([word, phonetic, cn, en, phrase, example]))

    with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(lines) + '\n')

    cet_count = sum(1 for e in entries.values() if {'cet4', 'cet6'} & e['tags'])
    phrase_count = sum(1 for e in entries.values() if e['phrase'])
    example_count = sum(1 for e in entries.values() if e['example'])
    print('词条总数:', len(entries))
    print('四六级词:', cet_count)
    print('有词组搭配:', phrase_count)
    print('有真题例句:', example_count)
    print('输出文件:', os.path.abspath(OUT))
    print('文件大小:', os.path.getsize(OUT), 'bytes')

if __name__ == '__main__':
    main()
