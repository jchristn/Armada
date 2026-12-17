from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_tier_enum import CaptainTierEnum
from ..models.duty_enum import DutyEnum
from ..models.mission_branch_strategy_enum import MissionBranchStrategyEnum
from ..models.mission_mode_enum import MissionModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.captain_target_input import CaptainTargetInput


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
    "Key",
    "ParentKey",
    "BranchStrategy",
    "OwnedPaths",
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
        key (None | str | Unset):
        parent_key (None | str | Unset):
        branch_strategy (MissionBranchStrategyEnum | None | Unset):
        owned_paths (list[str] | None | Unset):
    """

    title: str | Unset = UNSET
    description: str | Unset = UNSET
    tier: CaptainTierEnum | None | Unset = UNSET
    requested_captain_id: None | str | Unset = UNSET
    captain_target: CaptainTargetInput | None | Unset = UNSET
    employee: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    mode: MissionModeEnum | None | Unset = UNSET
    key: None | str | Unset = UNSET
    parent_key: None | str | Unset = UNSET
    branch_strategy: MissionBranchStrategyEnum | None | Unset = UNSET
    owned_paths: list[str] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain_target_input import CaptainTargetInput  # noqa: PLC0415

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
        if key is not UNSET:
            field_dict["Key"] = key
        if parent_key is not UNSET:
            field_dict["ParentKey"] = parent_key
        if branch_strategy is not UNSET:
            field_dict["BranchStrategy"] = branch_strategy
        if owned_paths is not UNSET:
            field_dict["OwnedPaths"] = owned_paths

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_target_input import CaptainTargetInput  # noqa: PLC0415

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

        mission_request = cls(
            title=title,
            description=description,
            tier=tier,
            requested_captain_id=requested_captain_id,
            captain_target=captain_target,
            employee=employee,
            duty=duty,
            mode=mode,
            key=key,
            parent_key=parent_key,
            branch_strategy=branch_strategy,
            owned_paths=owned_paths,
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
