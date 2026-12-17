from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="VesselDeploymentMetadata")

_WIRE_NAMES = camel_names(
    "EnvironmentCount",
    "HasDeployCommand",
    "HasRollbackCommand",
    "HasSmokeTestCommand",
    "HasHealthCheckCommand",
    "HasDeploymentVerificationCommand",
    "HasRollbackVerificationCommand",
)


@_attrs_define
class VesselDeploymentMetadata:
    """
    Attributes:
        environment_count (int):
        has_deploy_command (bool):
        has_rollback_command (bool):
        has_smoke_test_command (bool):
        has_health_check_command (bool):
        has_deployment_verification_command (bool):
        has_rollback_verification_command (bool):
    """

    environment_count: int
    has_deploy_command: bool
    has_rollback_command: bool
    has_smoke_test_command: bool
    has_health_check_command: bool
    has_deployment_verification_command: bool
    has_rollback_verification_command: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        environment_count = self.environment_count

        has_deploy_command = self.has_deploy_command

        has_rollback_command = self.has_rollback_command

        has_smoke_test_command = self.has_smoke_test_command

        has_health_check_command = self.has_health_check_command

        has_deployment_verification_command = self.has_deployment_verification_command

        has_rollback_verification_command = self.has_rollback_verification_command

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EnvironmentCount": environment_count,
                "HasDeployCommand": has_deploy_command,
                "HasRollbackCommand": has_rollback_command,
                "HasSmokeTestCommand": has_smoke_test_command,
                "HasHealthCheckCommand": has_health_check_command,
                "HasDeploymentVerificationCommand": has_deployment_verification_command,
                "HasRollbackVerificationCommand": has_rollback_verification_command,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        environment_count = d.pop("EnvironmentCount")

        has_deploy_command = d.pop("HasDeployCommand")

        has_rollback_command = d.pop("HasRollbackCommand")

        has_smoke_test_command = d.pop("HasSmokeTestCommand")

        has_health_check_command = d.pop("HasHealthCheckCommand")

        has_deployment_verification_command = d.pop("HasDeploymentVerificationCommand")

        has_rollback_verification_command = d.pop("HasRollbackVerificationCommand")

        vessel_deployment_metadata = cls(
            environment_count=environment_count,
            has_deploy_command=has_deploy_command,
            has_rollback_command=has_rollback_command,
            has_smoke_test_command=has_smoke_test_command,
            has_health_check_command=has_health_check_command,
            has_deployment_verification_command=has_deployment_verification_command,
            has_rollback_verification_command=has_rollback_verification_command,
        )

        vessel_deployment_metadata.additional_properties = d
        return vessel_deployment_metadata

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
