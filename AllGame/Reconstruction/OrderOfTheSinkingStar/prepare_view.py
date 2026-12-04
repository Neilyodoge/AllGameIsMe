from pathlib import Path
from PIL import Image
import numpy as np,cv2
from scipy.ndimage import distance_transform_edt
here=Path(__file__).resolve().parent
ref=here/'原版当前视角.jpg'
out=here.parents[1]/'Assets/_SinkingStarStudy/Textures'
rgb=np.array(Image.open(ref).convert('RGB'))
assert rgb.shape[:2]==(1440,2560)
# UI cursor is outside the game art. Preserve the original reference file for comparison.
cursor=np.zeros(rgb.shape[:2],'uint8');cv2.fillPoly(cursor,[np.array([(1598,524),(1625,531),(1623,539),(1616,541),(1612,552),(1603,552)])],255)
rgb=cv2.inpaint(rgb,cursor,3,cv2.INPAINT_TELEA)
actor=np.zeros_like(cursor);cv2.fillPoly(actor,[np.array([(1135,543),(1146,525),(1158,514),(1164,507),(1191,504),(1205,516),(1217,520),(1222,547),(1215,563),(1224,583),(1206,598),(1192,602),(1178,617),(1154,618),(1137,594)])],255)
back=cv2.inpaint(rgb,cv2.dilate(actor,np.ones((5,5),'uint8')),7,cv2.INPAINT_TELEA)
Image.fromarray(back).save(out/'OverworldCapturedLight.jpg',quality=96,subsampling=0)
Image.fromarray(rgb[491:627,1125:1231]).save(out/'QueenCurrentPose.png')
# Isolate water colour & caustics only. Fill areas behind terrain with nearest water samples
# so hiding a mesh does not leave an image of that object on the surface.
m=np.zeros_like(cursor)
for poly in [[(2037,0),(2559,0),(2559,351),(2185,359),(2170,433),(2054,459),(2002,499),(1994,548),(1902,565),(1903,625),(1732,625),(1724,379),(1705,359),(1715,296),(1823,286),(1822,240),(1900,241),(1910,199),(1980,173)],[(1537,726),(1523,653),(1616,633),(1636,903),(1544,904)],[(1734,733),(2018,732),(2057,812),(2242,819),(2277,805),(2559,805),(2559,1006),(2174,1010),(2159,919),(1762,905)],[(1033,824),(1428,824),(1484,816),(1533,822),(1537,920),(1616,925),(1632,1015),(1743,1028),(1761,1130),(1865,1137),(1877,1229),(1983,1235),(1998,1337),(2134,1344),(2124,1439),(1606,1439),(1586,1325),(1450,1320),(1463,1193),(1446,1121),(1347,1100),(1328,916),(1132,915),(1114,1115),(1224,1126),(1232,1251),(1324,1254),(1321,1335),(1094,1342),(706,1336),(696,1439),(443,1439),(469,1350),(563,1333),(576,1243),(682,1237),(706,1125),(803,1120),(814,1021),(910,1015),(924,926),(1023,919)]]:
 cv2.fillPoly(m,[np.array(poly)],255)
# Omit the central boulder and keep only water-hued samples, including the deep blue shore.
hsv=cv2.cvtColor(rgb,cv2.COLOR_RGB2HSV)
m[(hsv[:,:,0]<75)|(hsv[:,:,0]>146)]=0
# Pixels verified by a water-only coverage pass are usable outside the hand-traced polygons too.
coverage=here/'water-coverage.jpg'
if coverage.exists():
 vis=cv2.resize(np.asarray(Image.open(coverage).convert('L')),(2560,1440),interpolation=cv2.INTER_NEAREST)>240
 good=((hsv[:,:,0]>77)&(hsv[:,:,0]<146)) | (hsv[:,:,1]<38)
 m[vis & good]=255
m=cv2.erode(m,np.ones((5,5),'uint8'))
small=cv2.resize(rgb,(1280,720),interpolation=cv2.INTER_AREA);mask=cv2.resize(m,(1280,720),interpolation=cv2.INTER_NEAREST)>0
ids=distance_transform_edt(~mask,return_distances=False,return_indices=True)
water=small[tuple(ids)];Image.fromarray(water).save(out/'WaterCapturedColour.jpg',quality=94)

