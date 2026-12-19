from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_tier_enum import CaptainTierEnum
from ..models.duty_enum import DutyEnum
from ..models.mission_branch_strategy_enum import MissionBranchStrategyEnum
from ..models.mission_mode_enum import MissionModeEnum
from ..models.workspace_kind_enum import WorkspaceKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.captain_target_input import CaptainTargetInput
    from ..models.scratch_workspace_request_input import ScratchWorkspaceRequestInput
    from ..models.slice_estimate_input import SliceEstimateInput


T = TypeVar("T", bound="MissionRequest")

_WIRE_NAMES = camel_names(
    "Title",
    "Description",
    "Tier",
    "RequestedCaptainId",
    "CaptainTarget",
    "Employee",
    "Duty",
    "Mode",
    "WorkspaceKind",
    "Workspace",
    "Key",
    "ParentKey",
    "StartFromMissionId",
    "BranchStrategy",
    "OwnedPaths",
    "Estimate",
    "Verifier",
)


@_attrs_define
class MissionRequest:
    """
    Attributes:
        title (str | Unset):
        description (str | Unset):
        tier (CaptainTierEnum | None | Unset):
        requested_captain_id (None | str | Unset):
        captain_target (CaptainTargetInput | None | Unset):
        employee (None | str | Unset):
        duty (DutyEnum | None | Unset):
        mode (MissionModeEnum | None | Unset):
        workspace_kind (WorkspaceKindEnum | Unset):
        workspace (None | ScratchWorkspaceRequestInput | Unset):
        key (None | str | Unset):
        parent_key (None | str | Unset):
        start_from_mission_id (None | str | Unset):
        branch_strategy (MissionBranchStrategyEnum | None | Unset):
        owned_paths (list[str] | None | Unset):
        estimate (None | SliceEstimateInput | Unset):
        verifier (None | str | Unset):
    """

    title: str | Unset = UNSET
    description: str | Unset = UNSET
    tier: CaptainTierEnum | None | Unset = UNSET
    requested_captain_id: None | str | Unset = UNSET
    captain_target: CaptainTargetInput | None | Unset = UNSET
    employee: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    mode: MissionModeEnum | None | Unset = UNSET
    workspace_kind: WorkspaceKindEnum | Unset = UNSET
    workspace: None | ScratchWorkspaceRequestInput | Unset = UNSET
    key: None | str | Unset = UNSET
    parent_key: None | str | Unset = UNSET
    start_from_mission_id: None | str | Unset = UNSET
    branch_strategy: MissionBranchStrategyEnum | None | Unset = UNSET
    owned_paths: list[str] | None | Unset = UNSET
    estimate: None | SliceEstimateInput | Unset = UNSET
    verifier: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain_target_input import CaptainTargetInput  # noqa: PLC0415
        from ..models.scratch_workspace_request_input import ScratchWorkspaceRequestInput  # noqa: PLC0415
        from ..models.slice_estimate_input import SliceEstimateInput  # noqa: PLC0415

        title = self.title

        description = self.description

        tier: None | str | Unset
        if isinstance(self.tier, Unset):
            tier = UNSET
        elif isinstance(self.tier, CaptainTierEnum):
            tier = self.tier.value
        else:
            tier = self.tier

        requested_captain_id: None | str | Unset
        if isinstance(self.requested_captain_id, Unset):
            requested_captain_id = UNSET
        else:
            requested_captain_id = self.requested_captain_id

        captain_target: dict[str, Any] | None | Unset
        if isinstance(self.captain_target, Unset):
            captain_target = UNSET
        elif isinstance(self.captain_target, CaptainTargetInput):
            captain_target = self.captain_target.to_dict()
        else:
            captain_target = self.captain_target

        employee: None | str | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        else:
            employee = self.employee

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        mode: None | str | Unset
        if isinstance(self.mode, Unset):
            mode = UNSET
        elif isinstance(self.mode, MissionModeEnum):
            mode = self.mode.value
        else:
            mode = self.mode

        workspace_kind: str | Unset = UNSET
        if not isinstance(self.workspace_kind, Unset):
            workspace_kind = self.workspace_kind.value

        workspace: dict[str, Any] | None | Unset
        if isinstance(self.workspace, Unset):
            workspace = UNSET
        elif isinstance(self.workspace, ScratchWorkspaceRequestInput):
            workspace = self.workspace.to_dict()
        else:
            workspace = self.workspace

        key: None | str | Unset
        if isinstance(self.key, Unset):
            key = UNSET
        else:
            key = self.key

        parent_key: None | str | Unset
        if isinstance(self.parent_key, Unset):
            parent_key = UNSET
        else:
            parent_key = self.parent_key

        start_from_mission_id: None | str | Unset
        if isinstance(self.start_from_mission_id, Unset):
            start_from_mission_id = UNSET
        else:
            start_from_mission_id = self.start_from_mission_id

        branch_strategy: None | str | Unset
        if isinstance(self.branch_strategy, Unset):
            branch_strategy = UNSET
        elif isinstance(self.branch_strategy, MissionBranchStrategyEnum):
            branch_strategy = self.branch_strategy.value
        else:
            branch_strategy = self.branch_strategy

        owned_paths: list[str] | None | Unset
        if isinstance(self.owned_paths, Unset):
            owned_paths = UNSET
        elif isinstance(self.owned_paths, list):
            owned_paths = self.owned_paths

        else:
            owned_paths = self.owned_paths

        estimate: dict[str, Any] | None | Unset
        if isinstance(self.estimate, Unset):
            estimate = UNSET
        elif isinstance(self.estimate, SliceEstimateInput):
            estimate = self.estimate.to_dict()
        else:
            estimate = self.estimate

        verifier: None | str | Unset
        if isinstance(self.verifier, Unset):
            verifier = UNSET
        else:
            verifier = self.verifier

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if title is not UNSET:
            field_dict["Title"] = title
        if description is not UNSET:
            field_dict["Description"] = description
        if tier is not UNSET:
            field_dict["Tier"] = tier
        if requested_captain_id is not UNSET:
            field_dict["RequestedCaptainId"] = requested_captain_id
        if captain_target is not UNSET:
            field_dict["CaptainTarget"] = captain_target
        if employee is not UNSET:
            field_dict["Employee"] = employee
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if mode is not UNSET:
            field_dict["Mode"] = mode
        if workspace_kind is not UNSET:
            field_dict["WorkspaceKind"] = workspace_kind
        if workspace is not UNSET:
            field_dict["Workspace"] = workspace
        if key is not UNSET:
            field_dict["Key"] = key
        if parent_key is not UNSET:
            field_dict["ParentKey"] = parent_key
        if start_from_mission_id is not UNSET:
            field_dict["StartFromMissionId"] = start_from_mission_id
        if branch_strategy is not UNSET:
            field_dict["BranchStrategy"] = branch_strategy
        if owned_paths is not UNSET:
            field_dict["OwnedPaths"] = owned_paths
        if estimate is not UNSET:
            field_dict["Estimate"] = estimate
        if verifier is not UNSET:
            field_dict["Verifier"] = verifier

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_target_input import CaptainTargetInput  # noqa: PLC0415
        from ..models.scratch_workspace_request_input import ScratchWorkspaceRequestInput  # noqa: PLC0415
        from ..models.slice_estimate_input import SliceEstimateInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        title = d.pop("Title", UNSET)

        description = d.pop("Description", UNSET)

        def _parse_tier(data: object) -> CaptainTierEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                tier_type_0 = CaptainTierEnum(data)

                return tier_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTierEnum | None | Unset, data)

        tier = _parse_tier(d.pop("Tier", UNSET))

        def _parse_requested_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        requested_captain_id = _parse_requested_captain_id(d.pop("RequestedCaptainId", UNSET))

        def _parse_captain_target(data: object) -> CaptainTargetInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                captain_target_type_0 = CaptainTargetInput.from_dict(data)

                return captain_target_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTargetInput | None | Unset, data)

        captain_target = _parse_captain_target(d.pop("CaptainTarget", UNSET))

        def _parse_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee = _parse_employee(d.pop("Employee", UNSET))

        def _parse_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                duty_type_0 = DutyEnum(data)

                return duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        duty = _parse_duty(d.pop("Duty", UNSET))

        def _parse_mode(data: object) -> MissionModeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                mode_type_0 = MissionModeEnum(data)

                return mode_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionModeEnum | None | Unset, data)

        mode = _parse_mode(d.pop("Mode", UNSET))

        _workspace_kind = d.pop("WorkspaceKind", UNSET)
        workspace_kind: WorkspaceKindEnum | Unset
        if isinstance(_workspace_kind, Unset):
            workspace_kind = UNSET
        else:
            workspace_kind = WorkspaceKindEnum(_workspace_kind)

        def _parse_workspace(data: object) -> None | ScratchWorkspaceRequestInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                workspace_type_0 = ScratchWorkspaceRequestInput.from_dict(data)

                return workspace_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ScratchWorkspaceRequestInput | Unset, data)

        workspace = _parse_workspace(d.pop("Workspace", UNSET))

        def _parse_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        key = _parse_key(d.pop("Key", UNSET))

        def _parse_parent_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_key = _parse_parent_key(d.pop("ParentKey", UNSET))

        def _parse_start_from_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        start_from_mission_id = _parse_start_from_mission_id(d.pop("StartFromMissionId", UNSET))

        def _parse_branch_strategy(data: object) -> MissionBranchStrategyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                branch_strategy_type_0 = MissionBranchStrategyEnum(data)

                return branch_strategy_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionBranchStrategyEnum | None | Unset, data)

        branch_strategy = _parse_branch_strategy(d.pop("BranchStrategy", UNSET))

        def _parse_owned_paths(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                owned_paths_type_0 = cast(list[str], data)

                return owned_paths_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        owned_paths = _parse_owned_paths(d.pop("OwnedPaths", UNSET))

        def _parse_estimate(data: object) -> None | SliceEstimateInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                estimate_type_0 = SliceEstimateInput.from_dict(data)

                return estimate_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | SliceEstimateInput | Unset, data)

        estimate = _parse_estimate(d.pop("Estimate", UNSET))

        def _parse_verifier(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        verifier = _parse_verifier(d.pop("Verifier", UNSET))

        mission_request = cls(
            title=title,
            description=description,
            tier=tier,
            requested_captain_id=requested_captain_id,
            captain_target=captain_target,
            employee=employee,
            duty=duty,
            mode=mode,
            workspace_kind=workspace_kind,
            workspace=workspace,
            key=key,
            parent_key=parent_key,
            start_from_mission_id=start_from_mission_id,
            branch_strategy=branch_strategy,
            owned_paths=owned_paths,
            estimate=estimate,
            verifier=verifier,
        )

        mission_request.additional_properties = d
        return mission_request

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
