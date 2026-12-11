#!/usr/bin/env bash
set -euo pipefail
docker run --rm --entrypoint /bin/bash \
  -v "$GITHUB_WORKSPACE:/github/workspace" \
  -w /github/workspace/build/Android/gradle-export \
  "$ANDROID_IMAGE" -euo pipefail -c '
    p=/opt/unity/Editor/Data/PlaybackEngines/AndroidPlayer
    fail() { echo "::error::BRAX_GRADLE_TOOLCHAIN_MISSING $1"; exit 1; }
    echo "BRAX_GRADLE_TOOLCHAIN discovery"
    ls -ld "$p" "$p/SDK" "$p/NDK" "$p/OpenJDK" "$p/Tools/gradle" || true
    sdk=""
    for d in "$p/SDK" "${ANDROID_HOME:-}" "${ANDROID_SDK_ROOT:-}" /opt/android/sdk; do
      if [ -n "$d" ] && [ -d "$d/platforms" ] && [ -d "$d/build-tools" ]; then sdk="$d"; break; fi
    done
    [ -n "$sdk" ] || fail SDK
    ndk=""
    for d in "$p/NDK" "${ANDROID_NDK_HOME:-}" "${ANDROID_NDK_ROOT:-}" "$sdk"/ndk/*; do
      if [ -n "$d" ] && [ -f "$d/source.properties" ] && [ -d "$d/toolchains/llvm" ]; then ndk="$d"; break; fi
    done
    [ -n "$ndk" ] || fail NDK
    java=""
    for d in "$p/OpenJDK" "$p/Tools/OpenJDK/Linux" "$p/Tools/OpenJDK" "${JAVA_HOME:-}"; do
      if [ -n "$d" ] && [ -x "$d/bin/java" ]; then java="$d"; break; fi
    done
    if [ -z "$java" ]; then
      candidate=$(find "$p" -maxdepth 7 -name java -type f -executable -print -quit)
      if [ -n "$candidate" ]; then java=$(dirname "$(dirname "$candidate")"); fi
    fi
    [ -n "$java" ] || fail JAVA
    export JAVA_HOME="$java" ANDROID_HOME="$sdk" ANDROID_SDK_ROOT="$sdk" ANDROID_NDK_HOME="$ndk" ANDROID_NDK_ROOT="$ndk"
    export PATH="$JAVA_HOME/bin:$ANDROID_HOME/platform-tools:$PATH"
    # AGP CXX1100: Unity already sets android.ndkPath in its exported
    # Gradle configuration. Do not also set deprecated ndk.dir.
    printf "sdk.dir=%s\n" "$sdk" > local.properties
    echo "BRAX_NDK_CONFIGURATION single source; local.properties contains only sdk.dir"
    grep -nE "compileSdk|ndkPath|ndkVersion" launcher/build.gradle unityLibrary/build.gradle || true
    echo "BRAX_GRADLE_TOOLCHAIN SDK=$sdk NDK=$ndk JAVA=$java"
    "$JAVA_HOME/bin/java" -version
    grep "^Pkg.Revision" "$ndk/source.properties"
    # Unity distributions can contain only the Gradle jars, not bin/gradle.
    gradle=""
    for d in "$p/Tools/gradle" "$p/Tools/Gradle" "$p/Gradle" "${GRADLE_HOME:-}"; do
      if [ -n "$d" ] && [ -f "$d/bin/gradle" ]; then gradle="$d/bin/gradle"; break; fi
    done
    if [ -z "$gradle" ]; then gradle=$(find "$p" -maxdepth 8 -path "*/bin/gradle" -type f -print -quit); fi
    if [ -n "$gradle" ]; then
      cmd=(bash "$gradle")
    else
      launcher=$(find "$p" -maxdepth 8 -type f \( -name "gradle-launcher-*.jar" -o -name "gradle-gradle-cli-main-*.jar" \) -print -quit)
      if [ -n "$launcher" ]; then
        cmd=("$JAVA_HOME/bin/java" -cp "$(dirname "$launcher")/*" org.gradle.launcher.GradleMain)
      elif [ -f gradlew ] && [ -s gradle/wrapper/gradle-wrapper.jar ]; then
        cmd=(bash ./gradlew)
      else fail GRADLE; fi
    fi
    printf "BRAX_GRADLE_COMMAND %s\n" "${cmd[*]}"
    "${cmd[@]}" --version
    # Replace only exported tool paths, leave all game/build options intact.
    if [ -f gradle.properties ]; then
      sed -i "s|^unity.jdkPath=.*|unity.jdkPath=$java|;s|^unity.androidSdkPath=.*|unity.androidSdkPath=$sdk|;s|^unity.androidNdkPath=.*|unity.androidNdkPath=$ndk|;s|^org.gradle.java.home=.*|org.gradle.java.home=$java|" gradle.properties
    fi
    "${cmd[@]}" --no-daemon --stacktrace --max-workers=2 -Dorg.gradle.jvmargs="-Xmx4g -Dfile.encoding=UTF-8" :launcher:assembleRelease
  '
sudo chown -R "$(id -u):$(id -g)" build/Android
