const {Resvg}=require('@resvg/resvg-js'),fs=require('fs'),dir=require('path').join(process.argv[2] || require('path').resolve(__dirname,'../..'), 'Assets/TheHucer/Resources/Finale/');
function save(name,w,h,body){let s='<svg xmlns="http://www.w3.org/2000/svg" width="'+w+'" height="'+h+'" font-family="Arial">'+body+'</svg>';fs.writeFileSync(dir+name+'.png',new Resvg(s).render().asPng())}
const rect=(x,y,w,h,c,r=0)=>'<rect x="'+x+'" y="'+y+'" width="'+w+'" height="'+h+'" rx="'+r+'" fill="'+c+'"/>',t=(x,y,v,s,c='#222b32',center=false,bold=false)=>'<text x="'+x+'" y="'+y+'" fill="'+c+'" font-size="'+s+'" text-anchor="'+(center?'middle':'start')+'" font-weight="'+(bold?700:400)+'">'+v+'</text>';
for(let i=0;i<4;i++){
let a=rect(0,0,420,906,'#f9fbfe')+t(33,45,'06:12',18,'#141b25',false,true)+t(317,45,'4G   61%',15)+t(210,176,'113'.slice(0,i),57,'#0c1823',true)+t(210,221,i===3?'Cuộc gọi khẩn cấp':'',17,'#136bb6',true);
['','ABC','DEF','GHI','JKL','MNO','PQRS','TUV','WXYZ','','+',''].forEach((l,j)=>{let x=102+(j%3)*108,y=319+Math.floor(j/3)*103;
a+=rect(x-43,y-43,86,86,j===i-1&&i<3||j===2&&i===3?'#bfd4eb':'#e6ebf1',44)+t(x,y+7,'123456789*0#'[j],34,'#101d29',true)+t(x,y+25,l,11,'#222b32',true,true)})
a+=rect(168,693,84,84,'#27b365',44)+'<path fill="white" d="M189 716q4-4 11-3l7 14-5 6q5 9 14 12l6-6 12 6q1 7-4 12c-16 6-47-25-41-41"/>'+t(210,844,'Bàn phím',16,'#1273c5',true,true)+rect(145,884,130,5,'#122232',4);
save('Dial'+i,420,906,a)}
const paper='#f2ecdc',ink='#182934',red='#983629';
let letter=rect(0,0,720,996,paper)+rect(44,46,632,5,ink)+t(44,91,'H1   /   505                                      HÀ     •     01',23,ink,false,true)+t(44,164,'Lịch sử trò chuyện',50,ink,false,true)+rect(44,200,632,2,ink);
const rows=[['21:07    /    GIẢNG VIÊN','Thầy thích em. Tối nay đi riêng với thầy nhé?'],['21:13    /    HÀ','Em không muốn. Xin thầy đừng nhắn thế nữa.'],['21:15    /    GIẢNG VIÊN','Không nghe lời thì đừng mong qua môn.'],['21:16    /    GIẢNG VIÊN','Em nộp lại bao nhiêu lần, thầy đánh trượt','bấy nhiêu lần.'],['21:23    /    HÀ','Em chỉ muốn bản vẽ được chấm công bằng.']];
rows.forEach(([head,a,b],j)=>{let y=258+j*126+(j>3?35:0);letter+=t(44,y,head,19,head.includes('HÀ')?ink:red,false,true)+t(44,y+43,a,27)+(b?t(44,y+79,b,27):'')});
letter+=rect(44,901,632,2,ink)+t(44,950,'BẢN IN TỪ ĐIỆN THOẠI     /     05 TIN NHẮN',19,ink,false,true);save('Chat',720,996,letter);
let b=rect(0,0,720,996,paper)+rect(44,46,632,5,ink)+t(44,91,'H1   /   505                                      HÀ     •     02',23,ink,false,true)+t(44,164,'Ảnh đính kèm',50,ink,false,true);
for(let j=0;j<2;j++){let y=202+j*355;b+=rect(44,y,632,283,'#655c4e');
if(fs.existsSync(dir+'Still'+j+'.png')) b+='<image x="44" y="'+y+'" width="632" height="283" href="data:image/png;base64,'+fs.readFileSync(dir+'Still'+j+'.png').toString('base64')+'"/>';
b+=t(44,y+319,j?'18:42     /     SAU BUỔI CHẤM BÀI':'18:38     /     TẦNG 5',20,ink,false,true)}
save('Images',720,996,b+rect(44,901,632,2,ink)+t(44,950,'Hà ghi lại   /   “Mình bị trầm cảm. Mình sợ cả việc đến lớp.”',19,ink,false,true));
let c=rect(0,0,720,996,'#bb8955')+rect(44,0,11,996,'#875631')+rect(76,0,4,996,'#9a6741')+rect(128,154,523,312,paper)+rect(156,182,466,6,ink)+t(161,245,'H1      /      PHÒNG 505',28,red,false,true)+t(155,337,'HÀ',84,ink,false,true)+t(161,413,'TIN NHẮN    +    HÌNH ẢNH',24,ink,false,true)+rect(0,770,720,26,'#853b2e')+rect(0,774,720,5,'#a8563e');save('Folder',720,996,c);
let bytes=Buffer.alloc(44+44100*2);bytes.write('RIFF');bytes.writeUInt32LE(bytes.length-8,4);bytes.write('WAVEfmt ',8);[16,65537,44100,88200,1048578].forEach((v,i)=>bytes.writeUInt32LE(v,16+i*4));bytes.write('data',36);bytes.writeUInt32LE(bytes.length-44,40);for(let i=0;i<44100;i++){let x=i/44100;bytes.writeInt16LE(5500*(Math.sin(425*x*6.283)+.21*Math.sin(450*x*6.283))*Math.min(1,x*60,(1-x)*60),44+i*2)}fs.writeFileSync(dir+'Ring.wav',bytes);

