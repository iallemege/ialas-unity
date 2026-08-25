set(TARGET_NAME SkyboltIalas)

if(NOT IALAS_NATIVE_DIR)
	set(IALAS_NATIVE_DIR ${CMAKE_CURRENT_SOURCE_DIR}/../native)
endif()

if(NOT TARGET ialas)
	add_subdirectory(${IALAS_NATIVE_DIR} ${CMAKE_CURRENT_BINARY_DIR}/ialas)
endif()

add_library(${TARGET_NAME} ${SKYBOLT_PLUGINS_LIBRARY_TYPE} IalasPlugin.cpp)
target_link_libraries(${TARGET_NAME} SkyboltEngine ialas)
target_include_directories(${TARGET_NAME} PRIVATE ${IALAS_NATIVE_DIR}/include)
set_engine_plugin_target_properties(${TARGET_NAME})
skybolt_plugin_install(${TARGET_NAME})
