cmake_minimum_required(VERSION 3.16)
project(ialas LANGUAGES CXX)

add_library(ialas STATIC
	src/analog.cpp
	src/plant.cpp
	src/bemt.cpp
)
target_include_directories(ialas PUBLIC ${CMAKE_CURRENT_SOURCE_DIR}/include)
target_include_directories(ialas PRIVATE ${CMAKE_CURRENT_SOURCE_DIR}/src)
target_compile_features(ialas PUBLIC cxx_std_14)

if(MSVC)
	target_compile_options(ialas PRIVATE /W3)
else()
	target_compile_options(ialas PRIVATE -Wall -Wextra)
endif()

option(IALAS_BUILD_SMOKE "Build native C API smoke test" ON)
if(IALAS_BUILD_SMOKE)
	add_executable(ialas_smoke test/smoke.cpp)
	target_link_libraries(ialas_smoke PRIVATE ialas)
endif()
