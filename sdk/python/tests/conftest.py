"""A throwaway Admiral for the whole run (src/Test.Automated --serve-admiral): temporary data, free ports, stub agents."""

import json
import os
import subprocess
import time
from collections.abc import Iterator
from dataclasses import dataclass
from pathlib import Path

import pytest

from armada_client import ArmadaClient
from armada_client.api.users import post_users
from armada_client.api.vessels import get_vessels_by_id
from armada_client.models import UserMaster, UserUpsertRequest, Vessel

REPOSITORY = Path(__file__).resolve().parents[3]
START_TIMEOUT = 600.0
ADMIN_EMAIL = "admin@armada"
ADMIN_PASSWORD = "test-admin-password"  # TestAdmin.Password
EMAIL = "sdk@example.invalid"
ADMIN_PASSWORD = "test-admin-password"  # TestAdmin.Password in src/Test.Shared
PASSWORD = "a long enough password 42"


@dataclass(frozen=True)
class Admiral:
    url: str
    token: str
    vessel_id: str
    tenant_id: str


@pytest.fixture(scope="session")
def admiral(tmp_path_factory: pytest.TempPathFactory) -> Iterator[Admiral]:
    directory = tmp_path_factory.mktemp("admiral")
    info, log = directory / "admiral.json", directory / "admiral.log"
    command = ["dotnet", "run", "--project", str(REPOSITORY / "src" / "Test.Automated"), "--framework", "net10.0"]
    if os.environ.get("ARMADA_SDK_TEST_NO_BUILD") == "1":
        command.append("--no-build")
    with log.open("wb") as output:
        process = subprocess.Popen(
            [*command, "--", "--serve-admiral", str(info)], stdin=subprocess.PIPE, stdout=output, stderr=output
        )
        try:
            deadline = time.monotonic() + START_TIMEOUT
            while not info.exists():
                if process.poll() is not None or time.monotonic() > deadline:
                    pytest.fail("The Admiral did not start:\n" + log.read_text("utf-8", "replace")[-4000:])
                time.sleep(0.1)
            facts = json.loads(info.read_text("utf-8"))
            url, token, vessel_id = facts["BaseUrl"], facts["AdminToken"], facts["VesselId"]
            # Creating a user is for a signed-in person, and asks for the password again.
            with ArmadaClient(url) as client:
                client.sign_in(ADMIN_EMAIL, ADMIN_PASSWORD)
                client.elevate(ADMIN_PASSWORD)
                user = post_users.sync(
                    client=client,
                    body=UserUpsertRequest(email=EMAIL, password=PASSWORD, is_admin=True, is_tenant_admin=True),
                )
            assert isinstance(user, UserMaster)
            yield Admiral(url, token, vessel_id, user.tenant_id)
        finally:
            # The Admiral stops when its input ends.
            assert process.stdin is not None
            process.stdin.close()
            try:
                process.wait(timeout=60)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait()


@pytest.fixture
def client(admiral: Admiral) -> Iterator[ArmadaClient]:
    """A client signed in as a person."""
    with ArmadaClient(admiral.url) as signed_in:
        signed_in.sign_in(EMAIL, PASSWORD, admiral.tenant_id)
        yield signed_in


@pytest.fixture
def vessel(admiral: Admiral, client: ArmadaClient) -> Vessel:
    return get_vessels_by_id.sync(admiral.vessel_id, client=client)
