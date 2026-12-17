from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.captain import Captain
    from ..models.objective import Objective
    from ..models.objective_refinement_session import ObjectiveRefinementSession
    from ..models.vessel import Vessel


T = TypeVar("T", bound="ObjectiveRefinementSessionDetail")

_WIRE_NAMES = camel_names(
    "Session",
    "MessageCount",
    "Captain",
    "Vessel",
    "Objective",
)


@_attrs_define
class ObjectiveRefinementSessionDetail:
    """
    Attributes:
        session (ObjectiveRefinementSession):
        message_count (int):
        captain (Captain | None | Unset):
        vessel (None | Unset | Vessel):
        objective (None | Objective | Unset):
    """

    session: ObjectiveRefinementSession
    message_count: int
    captain: Captain | None | Unset = UNSET
    vessel: None | Unset | Vessel = UNSET
    objective: None | Objective | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain import Captain  # noqa: PLC0415
        from ..models.objective import Objective  # noqa: PLC0415
        from ..models.vessel import Vessel  # noqa: PLC0415

        session = self.session.to_dict()

        message_count = self.message_count

        captain: dict[str, Any] | None | Unset
        if isinstance(self.captain, Unset):
            captain = UNSET
        elif isinstance(self.captain, Captain):
            captain = self.captain.to_dict()
        else:
            captain = self.captain

        vessel: dict[str, Any] | None | Unset
        if isinstance(self.vessel, Unset):
            vessel = UNSET
        elif isinstance(self.vessel, Vessel):
            vessel = self.vessel.to_dict()
        else:
            vessel = self.vessel

        objective: dict[str, Any] | None | Unset
        if isinstance(self.objective, Unset):
            objective = UNSET
        elif isinstance(self.objective, Objective):
            objective = self.objective.to_dict()
        else:
            objective = self.objective

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Session": session,
                "MessageCount": message_count,
            }
        )
        if captain is not UNSET:
            field_dict["Captain"] = captain
        if vessel is not UNSET:
            field_dict["Vessel"] = vessel
        if objective is not UNSET:
            field_dict["Objective"] = objective

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain import Captain  # noqa: PLC0415
        from ..models.objective import Objective  # noqa: PLC0415
        from ..models.objective_refinement_session import ObjectiveRefinementSession  # noqa: PLC0415
        from ..models.vessel import Vessel  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        session = ObjectiveRefinementSession.from_dict(d.pop("Session"))

        message_count = d.pop("MessageCount")

        def _parse_captain(data: object) -> Captain | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                captain_type_0 = Captain.from_dict(data)

                return captain_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(Captain | None | Unset, data)

        captain = _parse_captain(d.pop("Captain", UNSET))

        def _parse_vessel(data: object) -> None | Unset | Vessel:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                vessel_type_0 = Vessel.from_dict(data)

                return vessel_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | Vessel, data)

        vessel = _parse_vessel(d.pop("Vessel", UNSET))

        def _parse_objective(data: object) -> None | Objective | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                objective_type_0 = Objective.from_dict(data)

                return objective_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Objective | Unset, data)

        objective = _parse_objective(d.pop("Objective", UNSET))

        objective_refinement_session_detail = cls(
            session=session,
            message_count=message_count,
            captain=captain,
            vessel=vessel,
            objective=objective,
        )

        objective_refinement_session_detail.additional_properties = d
        return objective_refinement_session_detail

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
