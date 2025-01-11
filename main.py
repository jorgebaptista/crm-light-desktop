import cv2 as cv
import mediapipe as mp

img = cv.imread("assets/shrek.jpg", cv.IMREAD_GRAYSCALE)
print(img.shape)
img = img * 2
cv.imshow("Shrek", img)
cv.waitKey(0)
cv.destroyAllWindows()
