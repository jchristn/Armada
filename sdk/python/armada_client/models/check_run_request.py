from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.check_run_type_enum import CheckRunTypeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="CheckRunRequest")

_WIRE_NAMES = camel_names(
    "VesselId",
    "WorkflowProfileId",
    "MissionId",
    "VoyageId",
    "DeploymentId",
    "Type",
    "EnvironmentName",
    "Label",
    "BranchName",
    "CommitHash",
    "CommandOverride",
)


@_attrs_define
class CheckRunRequest:
    """
    Attributes:
        vessel_id (str | Unset):
        workflow_profile_id (None | str | Unset):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        deployment_id (None | str | Unset):
        type_ (CheckRunTypeEnum | Unset):
        environment_name (None | str | Unset):
        label (None | str | Unset):
        branch_name (None | str | Unset):
        commit_hash (None | str | Unset):
        command_override (None | str | Unset):
    """

    vessel_id: str | Unset = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    deployment_id: None | str | Unset = UNSET
    type_: CheckRunTypeEnum | Unset = UNSET
    environment_name: None | str | Unset = UNSET
    label: None | str | Unset = UNSET
    branch_name: None | str | Unset = UNSET
    commit_hash: None | str | Unset = UNSET
    command_override: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        workflow_profile_id: None | str | Unset
        if isinstance(self.workflow_profile_id, Unset):
            workflow_profile_id = UNSET
        else:
            workflow_profile_id = self.workflow_profile_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        deployment_id: None | str | Unset
        if isinstance(self.deployment_id, Unset):
            deployment_id = UNSET
        else:
            deployment_id = self.deployment_id

        type_: str | Unset = UNSET
        if not isinstance(self.type_, Unset):
            type_ = self.type_.value

        environment_name: None | str | Unset
        if isinstance(self.environment_name, Unset):
            environment_name = UNSET
        else:
            environment_name = self.environment_name

        label: None | str | Unset
        if isinstance(self.label, Unset):
            label = UNSET
        else:
            label = self.label

        branch_name: None | str | Unset
        if isinstance(self.branch_name, Unset):
            branch_name = UNSET
        else:
            branch_name = self.branch_name

        commit_hash: None | str | Unset
        if isinstance(self.commit_hash, Unset):
            commit_hash = UNSET
        else:
            commit_hash = self.commit_hash

        command_override: None | str | Unset
        if isinstance(self.command_override, Unset):
            command_override = UNSET
        else:
            command_override = self.command_override

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if workflow_profile_id is not UNSET:
            field_dict["WorkflowProfileId"] = workflow_profile_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if deployment_id is not UNSET:
            field_dict["DeploymentId"] = deployment_id
        if type_ is not UNSET:
            field_dict["Type"] = type_
        if environment_name is not UNSET:
            field_dict["EnvironmentName"] = environment_name
        if label is not UNSET:
            field_dict["Label"] = label
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if commit_hash is not UNSET:
            field_dict["CommitHash"] = commit_hash
        if command_override is not UNSET:
            field_dict["CommandOverride"] = command_override

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId", UNSET)

        def _parse_workflow_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workflow_profile_id = _parse_workflow_profile_id(d.pop("WorkflowProfileId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_deployment_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deployment_id = _parse_deployment_id(d.pop("DeploymentId", UNSET))

        _type_ = d.pop("Type", UNSET)
        type_: CheckRunTypeEnum | Unset
        if isinstance(_type_, Unset):
            type_ = UNSET
        else:
            type_ = CheckRunTypeEnum(_type_)

        def _parse_environment_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_name = _parse_environment_name(d.pop("EnvironmentName", UNSET))

        def _parse_label(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        label = _parse_label(d.pop("Label", UNSET))

        def _parse_branch_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_name = _parse_branch_name(d.pop("BranchName", UNSET))

        def _parse_commit_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        commit_hash = _parse_commit_hash(d.pop("CommitHash", UNSET))

        def _parse_command_override(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        command_override = _parse_command_override(d.pop("CommandOverride", UNSET))

        check_run_request = cls(
            vessel_id=vessel_id,
            workflow_profile_id=workflow_profile_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            deployment_id=deployment_id,
            type_=type_,
            environment_name=environment_name,
            label=label,
            branch_name=branch_name,
            commit_hash=commit_hash,
            command_override=command_override,
        )

        check_run_request.additional_properties = d
        return check_run_request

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
