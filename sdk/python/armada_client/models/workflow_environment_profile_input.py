from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="WorkflowEnvironmentProfileInput")

_WIRE_NAMES = camel_names(
    "EnvironmentName",
    "DeployCommand",
    "RollbackCommand",
    "SmokeTestCommand",
    "HealthCheckCommand",
    "DeploymentVerificationCommand",
    "RollbackVerificationCommand",
)


@_attrs_define
class WorkflowEnvironmentProfileInput:
    """
    Attributes:
        environment_name (str | Unset):
        deploy_command (None | str | Unset):
        rollback_command (None | str | Unset):
        smoke_test_command (None | str | Unset):
        health_check_command (None | str | Unset):
        deployment_verification_command (None | str | Unset):
        rollback_verification_command (None | str | Unset):
    """

    environment_name: str | Unset = UNSET
    deploy_command: None | str | Unset = UNSET
    rollback_command: None | str | Unset = UNSET
    smoke_test_command: None | str | Unset = UNSET
    health_check_command: None | str | Unset = UNSET
    deployment_verification_command: None | str | Unset = UNSET
    rollback_verification_command: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        environment_name = self.environment_name

        deploy_command: None | str | Unset
        if isinstance(self.deploy_command, Unset):
            deploy_command = UNSET
        else:
            deploy_command = self.deploy_command

        rollback_command: None | str | Unset
        if isinstance(self.rollback_command, Unset):
            rollback_command = UNSET
        else:
            rollback_command = self.rollback_command

        smoke_test_command: None | str | Unset
        if isinstance(self.smoke_test_command, Unset):
            smoke_test_command = UNSET
        else:
            smoke_test_command = self.smoke_test_command

        health_check_command: None | str | Unset
        if isinstance(self.health_check_command, Unset):
            health_check_command = UNSET
        else:
            health_check_command = self.health_check_command

        deployment_verification_command: None | str | Unset
        if isinstance(self.deployment_verification_command, Unset):
            deployment_verification_command = UNSET
        else:
            deployment_verification_command = self.deployment_verification_command

        rollback_verification_command: None | str | Unset
        if isinstance(self.rollback_verification_command, Unset):
            rollback_verification_command = UNSET
        else:
            rollback_verification_command = self.rollback_verification_command

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if environment_name is not UNSET:
            field_dict["EnvironmentName"] = environment_name
        if deploy_command is not UNSET:
            field_dict["DeployCommand"] = deploy_command
        if rollback_command is not UNSET:
            field_dict["RollbackCommand"] = rollback_command
        if smoke_test_command is not UNSET:
            field_dict["SmokeTestCommand"] = smoke_test_command
        if health_check_command is not UNSET:
            field_dict["HealthCheckCommand"] = health_check_command
        if deployment_verification_command is not UNSET:
            field_dict["DeploymentVerificationCommand"] = deployment_verification_command
        if rollback_verification_command is not UNSET:
            field_dict["RollbackVerificationCommand"] = rollback_verification_command

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        environment_name = d.pop("EnvironmentName", UNSET)

        def _parse_deploy_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deploy_command = _parse_deploy_command(d.pop("DeployCommand", UNSET))

        def _parse_rollback_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rollback_command = _parse_rollback_command(d.pop("RollbackCommand", UNSET))

        def _parse_smoke_test_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        smoke_test_command = _parse_smoke_test_command(d.pop("SmokeTestCommand", UNSET))

        def _parse_health_check_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        health_check_command = _parse_health_check_command(d.pop("HealthCheckCommand", UNSET))

        def _parse_deployment_verification_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deployment_verification_command = _parse_deployment_verification_command(
            d.pop("DeploymentVerificationCommand", UNSET)
        )

        def _parse_rollback_verification_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rollback_verification_command = _parse_rollback_verification_command(
            d.pop("RollbackVerificationCommand", UNSET)
        )

        workflow_environment_profile_input = cls(
            environment_name=environment_name,
            deploy_command=deploy_command,
            rollback_command=rollback_command,
            smoke_test_command=smoke_test_command,
            health_check_command=health_check_command,
            deployment_verification_command=deployment_verification_command,
            rollback_verification_command=rollback_verification_command,
        )

        workflow_environment_profile_input.additional_properties = d
        return workflow_environment_profile_input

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
