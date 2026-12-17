from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.check_run_type_enum import CheckRunTypeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="GitHubActionsSyncRequest")

_WIRE_NAMES = camel_names(
    "VesselId",
    "WorkflowProfileId",
    "DeploymentId",
    "EnvironmentName",
    "BranchName",
    "CommitHash",
    "WorkflowName",
    "RunStatus",
    "TypeOverride",
    "RunCount",
    "PageNumber",
)


@_attrs_define
class GitHubActionsSyncRequest:
    """
    Attributes:
        vessel_id (None | str | Unset):
        workflow_profile_id (None | str | Unset):
        deployment_id (None | str | Unset):
        environment_name (None | str | Unset):
        branch_name (None | str | Unset):
        commit_hash (None | str | Unset):
        workflow_name (None | str | Unset):
        run_status (None | str | Unset):
        type_override (CheckRunTypeEnum | None | Unset):
        run_count (int | Unset):
        page_number (int | Unset):
    """

    vessel_id: None | str | Unset = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    deployment_id: None | str | Unset = UNSET
    environment_name: None | str | Unset = UNSET
    branch_name: None | str | Unset = UNSET
    commit_hash: None | str | Unset = UNSET
    workflow_name: None | str | Unset = UNSET
    run_status: None | str | Unset = UNSET
    type_override: CheckRunTypeEnum | None | Unset = UNSET
    run_count: int | Unset = UNSET
    page_number: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        workflow_profile_id: None | str | Unset
        if isinstance(self.workflow_profile_id, Unset):
            workflow_profile_id = UNSET
        else:
            workflow_profile_id = self.workflow_profile_id

        deployment_id: None | str | Unset
        if isinstance(self.deployment_id, Unset):
            deployment_id = UNSET
        else:
            deployment_id = self.deployment_id

        environment_name: None | str | Unset
        if isinstance(self.environment_name, Unset):
            environment_name = UNSET
        else:
            environment_name = self.environment_name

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

        workflow_name: None | str | Unset
        if isinstance(self.workflow_name, Unset):
            workflow_name = UNSET
        else:
            workflow_name = self.workflow_name

        run_status: None | str | Unset
        if isinstance(self.run_status, Unset):
            run_status = UNSET
        else:
            run_status = self.run_status

        type_override: None | str | Unset
        if isinstance(self.type_override, Unset):
            type_override = UNSET
        elif isinstance(self.type_override, CheckRunTypeEnum):
            type_override = self.type_override.value
        else:
            type_override = self.type_override

        run_count = self.run_count

        page_number = self.page_number

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if workflow_profile_id is not UNSET:
            field_dict["WorkflowProfileId"] = workflow_profile_id
        if deployment_id is not UNSET:
            field_dict["DeploymentId"] = deployment_id
        if environment_name is not UNSET:
            field_dict["EnvironmentName"] = environment_name
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if commit_hash is not UNSET:
            field_dict["CommitHash"] = commit_hash
        if workflow_name is not UNSET:
            field_dict["WorkflowName"] = workflow_name
        if run_status is not UNSET:
            field_dict["RunStatus"] = run_status
        if type_override is not UNSET:
            field_dict["TypeOverride"] = type_override
        if run_count is not UNSET:
            field_dict["RunCount"] = run_count
        if page_number is not UNSET:
            field_dict["PageNumber"] = page_number

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_workflow_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workflow_profile_id = _parse_workflow_profile_id(d.pop("WorkflowProfileId", UNSET))

        def _parse_deployment_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deployment_id = _parse_deployment_id(d.pop("DeploymentId", UNSET))

        def _parse_environment_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_name = _parse_environment_name(d.pop("EnvironmentName", UNSET))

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

        def _parse_workflow_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workflow_name = _parse_workflow_name(d.pop("WorkflowName", UNSET))

        def _parse_run_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        run_status = _parse_run_status(d.pop("RunStatus", UNSET))

        def _parse_type_override(data: object) -> CheckRunTypeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                type_override_type_0 = CheckRunTypeEnum(data)

                return type_override_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CheckRunTypeEnum | None | Unset, data)

        type_override = _parse_type_override(d.pop("TypeOverride", UNSET))

        run_count = d.pop("RunCount", UNSET)

        page_number = d.pop("PageNumber", UNSET)

        git_hub_actions_sync_request = cls(
            vessel_id=vessel_id,
            workflow_profile_id=workflow_profile_id,
            deployment_id=deployment_id,
            environment_name=environment_name,
            branch_name=branch_name,
            commit_hash=commit_hash,
            workflow_name=workflow_name,
            run_status=run_status,
            type_override=type_override,
            run_count=run_count,
            page_number=page_number,
        )

        git_hub_actions_sync_request.additional_properties = d
        return git_hub_actions_sync_request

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
