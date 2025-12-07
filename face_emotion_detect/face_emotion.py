import mediapipe as mp
import cv2
import socket
import struct
import json
import math
from deepface import DeepFace
from collections import deque
import numpy as np

# -------------------参数区------------------
# 全局情绪数据字典
data = {
    "emotion_label": 4,    # 情绪标签 (1-6) 1高兴、2不高兴、3惊讶、4中性、5未知
    "emotion_level": 1,    # 情绪等级 (0-4)
    "detect_face": True
}
emotion_sums = {
    'angry': 0,
    'disgust': 0,
    'fear': 0,
    'happy': 0,
    'sad': 0,
    'surprise': 0,
    'neutral': 0
}                           # 10秒内的情绪总和
average_emotions = {
    'angry': 0,
    'disgust': 0,
    'fear': 0,
    'happy': 0,
    'sad': 0,
    'surprise': 0,
    'neutral': 0
}                           # 10秒内的平均情绪
frame_count = 0             # 帧数量，用来判断是否到达10秒
error_num = 0               # 检测不到脸部的错误数量
q = deque(maxlen=10)        # 100秒窗口队列

# ---------------------函数区----------------------
# 更新情绪字典
def update_emotion_data(average_emotion, detect_face):
    """
    根据面部情绪统计数据更新情绪数据
    参数: average_emotion - 字典，包含7种情绪在10秒内的平均比例
    """
    global data, q
    # 统计队列中高兴和不高兴的数量
    count_happy = list(q).count(1)
    count_not_happy = list(q).count(2)

    # 是否检测到脸
    if not detect_face:
        q.append(5)
        data["detect_face"] = False
    # 检查入队的Happy情绪是否超过10%
    elif average_emotion.get('happy', 0) > 10:
        data["detect_face"] = True
        # 根据Happy比例微调等级
        if average_emotion.get('happy', 0) > 30:
            data["emotion_level"] = 2
        # 将"1"插入队列末位
        q.append(1)
    # 检查入队的负面情绪是否超过30%
    elif any(average_emotion.get(emotion, 0) > 30 for emotion in ['sad', 'angry', 'disgust', 'fear']):
        data["detect_face"] = True
        # 将"2"插入队列末位
        q.append(2)
    # 既没有Happy超过10%，也没有负面情绪超过30%
    else:
        data["detect_face"] = True
        # 比较Surprise和Neutral
        surprise_level = average_emotion.get('surprise', 0)
        if surprise_level > 10 and list(q).count(5) < 5:
            # Surprise比较大，更新为惊讶
            data["emotion_label"] = 3
            data["emotion_level"] = 1
            q.append(3)
        else:
            # 否则为中性情感，插入"4"
            q.append(4)

    # 根据队列中Unknow、Happy、Not_happy的数量调整情绪标签和等级
    if list(q).count(5) >= 5:
        data["emotion_label"] = 5
        data["emotion_level"] = 1
    # 如果超过6个窗口为未知，则情绪为未知，且累加数据全部清空
    elif 0 < count_happy:
        match count_happy:
            case count if count <= 3:
                # 当count_happy在0到3时的处理逻辑
                data["emotion_label"] = 1
                data["emotion_level"] = 1
                pass
            case count if 4 <= count <= 7:
                # 当count_happy在4到7时的处理逻辑
                data["emotion_label"] = 1
                data["emotion_level"] = 2
                pass
            case count if count >= 8:
                # 当count_happy大于等于8时的处理逻辑
                data["emotion_label"] = 1
                data["emotion_level"] = 3
                pass
    elif 0 < count_not_happy:
        match count_happy:
            case count if count <= 2:
                # 当count_not_happy在0到2时的处理逻辑
                data["emotion_label"] = 2
                data["emotion_level"] = 1
                pass
            case count if 2 <= count <= 6:
                # 当count_not_happy在3到6时的处理逻辑
                data["emotion_label"] = 2
                data["emotion_level"] = 2
                pass
            case count if count >= 7:
                # 当count_not_happy大于等于7时的处理逻辑
                data["emotion_label"] = 2
                data["emotion_level"] = 3
                pass
    else:
        data["emotion_label"] = 4
        data["emotion_level"] = 1

# 分析并发送情绪数据的函数
def analyze_emotion(conn, frame):
    global emotion_sums, frame_count, error_num, average_emotions

    # 分析情绪数据
    try:
        # 分析表情
        result = DeepFace.analyze(img_path=frame, actions=['emotion'], enforce_detection=True)
        emotions = result[0]['emotion']
        for emotion in emotion_sums.keys():
            emotion_sums[emotion] += emotions[emotion]
        frame_count += 1
        error_num = 0

        # 打印结果
        dominant_emotion = result[0]['dominant_emotion']
        data["detect_face"] = True

        # 在矩形框上方显示主导情绪
        # cv2.putText(frame, dominant_emotion, (20,20),cv2.FONT_HERSHEY_SIMPLEX, 0.8, (0, 255, 0), 2)

        # 每100帧计算平均值并重置
        if frame_count >= 100:
            # 计算20秒内的平均情绪置信度
            average_emotions = {}
            for emotion, total in emotion_sums.items():
                average_emotions[emotion] = total / 100
            # 重置计数器和累加字典
            emotion_sums = {key: 0 for key in emotion_sums.keys()}
            frame_count = 0
            # 入队并打印10秒内的平均情绪
            update_emotion_data(average_emotions, True)
            for emotion, avg in average_emotions.items():
                print(f"{emotion}: {avg:.2f}%")
            print(list(q))
            print(data)
    except Exception as e:
        cv2.putText(frame, f"{e}", (20, 20),
                    cv2.FONT_HERSHEY_SIMPLEX, 0.8, (0, 255, 0), 2)
        error_num += 1
        data["detect_face"] = False
        if error_num >= 150:
            update_emotion_data(average_emotions, False)
            error_num = 0
            print(list(q))
            print(data)
    # 发送情绪数据
    try:
        json_str = json.dumps(data)
        json_bytes = json_str.encode('utf-8')
        # 发送：4字节长度 + JSON数据
        length = len(json_bytes)
        conn.sendall(length.to_bytes(4, 'little'))  # 小端字节序
        conn.sendall(json_bytes)
        print(f"发送: {data}")
    except Exception as e:
        print(f"错误: {e}")

# 输入两个归一化坐标 (x,y)，返回它们的 Euclidean 距离（归一化）
def norm_distance(lm1, lm2):
    return math.hypot(lm1[0]-lm2[0], lm1[1]-lm2[1])

# --------------------运行区----------------------

# 本地socket
host = '127.0.0.1'

# 传输情绪数据的socket
server_socket = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
server_socket.bind((host, 5000))
server_socket.listen(5)

# 传输图像的socket
image_socket = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
image_socket.bind((host, 5001))
image_socket.listen(5)

print(f"服务器在监听 {host}:5000 and 5001")
conn, addr = server_socket.accept()
image_conn, addr_ = image_socket.accept()
print(f"连接来自: {addr_}")
print(f"连接来自: {addr}")

# 开启摄像头
cap = cv2.VideoCapture(0)

while True:
    # 读取每一帧
    ret, frame = cap.read()
    frame = cv2.flip(frame, 1)

    analyze_emotion(conn, frame)    
    # 发送前置摄像头图像
    try:
        # 编码 JPEG
        encode_param = [int(cv2.IMWRITE_JPEG_QUALITY), 80]
        success, encoded = cv2.imencode('.jpg', frame, encode_param)
        if not success:
            continue
        else:
            image_data = encoded.tobytes()
            # 发送 4 字节长度前缀（big-endian unsigned int） + 数据
            length_prefix = struct.pack('>I', len(image_data))
            image_conn.sendall(length_prefix + image_data)
            print(f"发送图像")
    except Exception as e:
        print(f"错误: {e}") 

    # cv2.imshow("face",frame)

# 释放资源
cap.release()
cv2.destroyAllWindows()
# conn.close()
# image_conn.close()
# server_socket.close()


